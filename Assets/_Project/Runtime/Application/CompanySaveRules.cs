using System;
using System.Collections.Generic;
using RDTransport.Core;
using static RDTransport.Application.DispatchSession;
using static RDTransport.Application.UpgradeRules;

namespace RDTransport.Application
{
	public static class CompanySaveRules
	{
		private const int LegacyContractCount = 12;
		private const int MaxTripSpeed = 1000;

		public static void UpgradeVersionOne(CompanySnapshot save)
		{
			if (save == null || save.version != 1)
				return;

			save.ridgeDepot = false;
			save.via = new int[LegacyContractCount];
			Array.Fill(save.via, NoTown);
			save.readyAt = new long[LegacyContractCount];
			if (save.trucks != null)
			{
				foreach (TruckSnapshot truck in save.trucks)
				{
					if (truck == null)
						continue;

					truck.extraOrders = Array.Empty<int>();
					truck.line = new LineSnapshot();
					truck.stop = NoTown;
					truck.pickup = NoTown;
					if (truck.order >= 0 && truck.order < LegacyContractCount)
					{
						Contract contract = Region.Contracts[truck.order];
						truck.pickup = contract.Origin;
						truck.stop = contract.Destination;
					}
				}
			}

			save.version = 2;
		}

		public static void UpgradeVersionTwo(CompanySnapshot save)
		{
			if (save == null || save.version != 2 || save.orders?.Length != LegacyContractCount ||
			    save.payouts?.Length != LegacyContractCount || save.via?.Length != LegacyContractCount ||
			    save.readyAt?.Length != LegacyContractCount)
				return;

			int count = Region.Contracts.Count;
			Array.Resize(ref save.orders, count);
			Array.Resize(ref save.payouts, count);
			Array.Resize(ref save.via, count);
			Array.Fill(save.via, NoTown, LegacyContractCount, count - LegacyContractCount);
			Array.Resize(ref save.readyAt, count);
			save.homeColdStorage = false;
			save.ridgeColdStorage = false;
			save.coldOffersStart = save.tick;
			save.version = 3;
		}

		public static void UpgradeVersionThree(CompanySnapshot save)
		{
			if (save == null || save.version != 3)
				return;

			save.alderUpgrades = default;
			save.ridgeUpgrades = default;
			if (save.trucks != null)
			{
				foreach (TruckSnapshot truck in save.trucks)
				{
					if (truck != null)
						truck.upgrades = default;
				}
			}

			save.version = 4;
		}

		/// <summary>Format 5 adds town stock, demand, and traded cargo. Older companies get the start stock of a new one.</summary>
		public static void UpgradeVersionFour(CompanySnapshot save)
		{
			if (save == null || save.version != 4)
				return;

			TownMarkets.Reset(save);
			save.tradeIncome = 0;
			if (save.trucks != null)
			{
				foreach (TruckSnapshot truck in save.trucks)
				{
					if (truck != null)
						truck.cargo = Array.Empty<CargoSnapshot>();
				}
			}

			save.version = 5;
		}

		public static void UpgradeVersionFive(CompanySnapshot save)
		{
			int authored = Region.Contracts.Count;
			if (save == null || save.version != 5 || save.orders?.Length != authored ||
			    save.payouts?.Length != authored || save.via?.Length != authored ||
			    save.readyAt?.Length != authored || save.tick < 0)
				return;

			ContractBoard.Initialize(save, 0);
			save.version = CompanySnapshot.CurrentVersion;
		}

		/// <summary>Moves saved stock and demand to the current catalog, which can have other goods and caps than the save.</summary>
		public static void MatchTradeCatalog(CompanySnapshot save)
		{
			if (save is { version: CompanySnapshot.CurrentVersion, stocks: not null, demands: not null })
				TownMarkets.MatchCatalog(save);
		}

		public static bool IsValid(CompanySnapshot save)
		{
			int count = Region.Contracts.Count + (save?.renewableOrders?.Length ?? 0);
			if (save == null || save.renewableOrders == null || save.version != CompanySnapshot.CurrentVersion || save.territoryId != Region.Id || save.cash < 0 ||
			    save.tick < 0 || save.orders?.Length != count || save.payouts?.Length != count ||
			    save.via?.Length != count || save.readyAt?.Length != count || save.trucks == null ||
			    save.trucks.Length < 1 || save.trucks.Length > MaxFleet ||
			    save.coldOffersStart < 0 || save.coldOffersStart > save.tick || (save.ridgeColdStorage && !save.ridgeDepot) || !ValidDepotLevels(save) ||
			    save.tradeIncome < 0 || !TownMarkets.IsValid(save) || !ContractBoard.IsValid(save))
				return false;

			HashSet<int> active = new();
			int[,] storage = new int[Region.Towns.Count, 2];
			for (int index = 0; index < save.trucks.Length; index++)
			{
				if (!ValidTruck(save, index, active, storage))
					return false;
			}

			long maxCash = (long)CompanySnapshot.StartingCash + save.tradeIncome;
			for (int index = 0; index < count; index++)
			{
				OrderStatus status = save.orders[index];
				int payout = save.payouts[index];
				int via = save.via[index];
				Contract contract = ContractBoard.Describe(save, index);
				if (!Enum.IsDefined(typeof(OrderStatus), status) ||
				    (status == OrderStatus.InTransit) != active.Contains(index) ||
				    (via != NoTown && (!IsOpenDepot(via, save.ridgeDepot) || via == contract.Origin || via == contract.Destination ||
				                       status == OrderStatus.Offered ||
				                       (contract.CargoClass == CargoClass.Chilled && !IsColdOpen(via, save)))))
					return false;

				if (status == OrderStatus.AtDepot)
				{
					if (via == NoTown || save.readyAt[index] <= 0 || save.readyAt[index] > save.tick + count * HandlingTicks)
						return false;

					storage[via, (int)contract.CargoClass] += contract.Volume;
				}
				else if (save.readyAt[index] != 0)
				{
					return false;
				}

				if (status == OrderStatus.Delivered)
				{
					if (payout != contract.Payout && payout != contract.Payout / 2)
						return false;

					maxCash += payout;
				}
				else if (payout != 0)
				{
					return false;
				}
			}

			return save.cash <= maxCash && ValidDepotStock(save, storage, Region.Home) && ValidDepotStock(save, storage, Ridge);
		}

		private static bool ValidDepotStock(CompanySnapshot save, int[,] stock, int town)
		{
			DepotLevels levels = DepotLevelsAt(save, town);
			int dryCapacity = IsOpenDepot(town, save.ridgeDepot) ? DepotCapacity(town, CargoClass.Dry, levels) : 0;
			int coldCapacity = IsColdOpen(town, save) ? DepotCapacity(town, CargoClass.Chilled, levels) : 0;
			return stock[town, (int)CargoClass.Dry] <= dryCapacity && stock[town, (int)CargoClass.Chilled] <= coldCapacity;
		}

		private static bool ValidTruck(CompanySnapshot save, int index, HashSet<int> active, int[,] storage)
		{
			TruckSnapshot truck = save.trucks[index];
			int count = save.orders.Length;
			if (truck == null || truck.type < 0 || truck.type >= Region.TruckTypes.Count ||
			    (index == 0 && truck.type != 0) || !ValidTown(truck.town) || truck.order < -1 || truck.order >= count ||
			    truck.extraOrders == null || truck.extraOrders.Length >= count || (truck.order == -1 && truck.extraOrders.Length != 0) ||
			    !ValidLine(truck, save.tick) || !ValidTruckLevels(truck.upgrades) || !ValidNextStops(truck) || !ValidCargo(truck))
				return false;

			if (!truck.Driving)
				return !truck.prepaidDelivery && truck.stop == NoTown && truck.pickup == NoTown && truck.order == -1 && truck.departure == 0 && truck.tripSpeed == 0;

			if (truck.prepaidDelivery && (truck.order != -1 || index != Array.FindIndex(save.trucks, item => item is { prepaidDelivery: true })))
				return false;

			if (!ValidTown(truck.pickup) || !ValidTown(truck.stop) || truck.pickup == truck.stop ||
			    truck.departure < 0 || truck.departure > save.tick || (truck.order == -1 && truck.pickup != truck.town))
				return false;

			// A trip keeps its speed even when a later version of the game changes the model.
			if (truck.tripSpeed < 0 || truck.tripSpeed > MaxTripSpeed)
				return false;

			TruckType type = Region.TruckTypes[truck.type];
			int volume = TradedPallets(truck);
			foreach (int order in truck.Cargo())
			{
				if (order < 0 || order >= count || !active.Add(order))
					return false;

				Contract contract = ContractBoard.Describe(save, order);
				if (!type.Supports(contract.CargoClass))
					return false;

				int via = save.via[order];
				bool transfer = truck.stop != contract.Destination;
				if (transfer)
				{
					if (truck.stop != via || truck.pickup != contract.Origin)
						return false;

					storage[truck.stop, (int)contract.CargoClass] += contract.Volume;
				}
				else
				{
					if (truck.pickup != (via == NoTown ? contract.Origin : via))
						return false;

					if (via != NoTown && IsOpenDepot(via, save.ridgeDepot) && IsWaitingForPickup(truck, via, save.tick))
						storage[via, (int)contract.CargoClass] += contract.Volume;
				}

				volume += contract.Volume;
			}

			long arrival = truck.departure + RouteFor(truck, truck.town, truck.pickup).Ticks +
			              RouteFor(truck, truck.pickup, truck.stop).Ticks;
			return arrival > save.tick && volume <= TruckCapacity(truck);
		}

		private static bool ValidNextStops(TruckSnapshot truck)
		{
			if (truck.nextStops == null)
				return false;

			if (truck.nextStops.Length == 0)
				return true;

			if (!truck.Driving || truck.order != -1 || truck.prepaidDelivery || truck.Line != null)
				return false;

			HashSet<int> towns = new() { truck.town, truck.stop };
			foreach (int stop in truck.nextStops)
			{
				if (!ValidTown(stop) || !towns.Add(stop))
					return false;
			}

			return true;
		}

		private static bool ValidCargo(TruckSnapshot truck)
		{
			if (truck.cargo == null)
				return false;

			TruckType type = Region.TruckTypes[truck.type];
			HashSet<(int Good, int Stop)> lots = new();
			long pallets = 0;
			foreach (CargoSnapshot lot in truck.cargo)
			{
				if (lot.good < 0 || lot.good >= TradeCatalog.Goods.Count || lot.pallets <= 0 ||
				    (lot.stop != CargoLot.NoStop && (!truck.Driving || (lot.stop != truck.stop && Array.IndexOf(truck.nextStops, lot.stop) < 0))) ||
				    !type.Supports(TradeCatalog.Goods[lot.good].CargoClass) || !lots.Add((lot.good, lot.stop)))
					return false;

				pallets += lot.pallets;
			}

			return pallets <= TruckCapacity(truck);
		}

		private static bool ValidLine(TruckSnapshot truck, long tick)
		{
			LineSnapshot line = truck.Line;
			return line == null || (ValidTown(line.first) && ValidTown(line.second) && line.first != line.second &&
			                        line.HasStop(truck.town) && (!truck.Driving || (line.OtherStop(truck.town) == truck.stop &&
			                        truck.pickup == truck.town)) && line.interval >= MinInterval && line.interval <= MaxInterval &&
			                        line.nextDeparture > tick && line.nextDeparture <= tick + line.interval &&
			                        Enum.IsDefined(typeof(LineStatus), line.status));
		}

		internal static bool ValidTown(int town) => town >= 0 && town < Region.Towns.Count;
	}
}
