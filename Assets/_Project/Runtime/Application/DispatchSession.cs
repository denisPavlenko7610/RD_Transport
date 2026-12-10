using System;
using System.Collections.Generic;
using System.Linq;
using RDTransport.Core;

namespace RDTransport.Application
{
	public sealed class DispatchQuote
	{
		public Route Pickup { get; }
		public Route Delivery { get; }
		public int Stop => Delivery.Stops[Delivery.Stops.Length - 1];
		public int Arrival { get; }
		public int Handling { get; }
		public int VehiclePremium { get; }
		public int Cost => Pickup.Cost + Delivery.Cost + Handling + VehiclePremium;
		public int Payout { get; }

		public DispatchQuote(Route pickup, Route delivery, int departure, int handling, int vehiclePremium, int payout)
		{
			Pickup = pickup;
			Delivery = delivery;
			Arrival = departure + pickup.Ticks + delivery.Ticks;
			Handling = handling;
			VehiclePremium = vehiclePremium;
			Payout = payout;
		}
	}

	public sealed partial class DispatchSession
	{
		public const int MaxTick = 1_000_000;
		public const int Ridge = 2;
		public const int DepotPrice = 240;
		public const int ColdStoragePrice = 160;
		public const int HandlingTicks = 3;
		public const int HandlingFee = 20;
		private const int NoTown = -1;

		private readonly CompanySnapshot _state;
		private readonly Contract[] _loadingOrder;

		public int Tick => _state.tick;
		public int Cash => _state.cash;
		public int TruckCount => _state.trucks.Length;
		public bool HasTruckType(int type) => Array.Exists(_state.trucks, truck => truck.type == type);
		public bool RidgeOpen => _state.ridgeDepot;
		public bool CanOpenRidge => !RidgeOpen && Cash >= DepotPrice && Array.IndexOf(_state.orders, OrderStatus.Delivered) >= 0;

		public DispatchSession(CompanySnapshot snapshot)
		{
			if (!IsValid(snapshot))
				throw new ArgumentException("Company snapshot is invalid.", nameof(snapshot));

			_state = snapshot.Copy();
			_loadingOrder = Region.Contracts.OrderBy(contract => Deadline(contract.Id))
				.ThenBy(contract => contract.Id).ToArray();
		}

		public static CompanySnapshot NewCompany() => new()
		{
			orders = new OrderStatus[Region.Contracts.Count],
			payouts = new int[Region.Contracts.Count],
			trucks = new[] { new TruckSnapshot() },
			via = DirectOrders(),
			readyAt = new int[Region.Contracts.Count]
		};

		public CompanySnapshot Capture() => _state.Copy();
		public OrderStatus Status(int order) => _state.orders[order];
		public int Payout(int order) => _state.payouts[order];
		public TruckSnapshot Truck(int index) => _state.trucks[index].Copy();
		public bool Expired(int order) => Status(order) == OrderStatus.Offered && Tick > Deadline(order);
		public bool HasDepot(int town) => IsOpenDepot(town, RidgeOpen);
		public bool HasColdStorage(int town) => IsColdOpen(town, _state);
		public bool CanInstallColdStorage(int town) => HasDepot(town) && !HasColdStorage(town) && Cash >= ColdStoragePrice;

		public int Deadline(int order)
		{
			Contract contract = Region.Contracts[order];
			return contract.Deadline + (contract.CargoClass == CargoClass.Chilled ? _state.coldOffersStart : 0);
		}

		public int DeliveryPayout(int order, int arrival)
		{
			int payout = Region.Contracts[order].Payout;
			return arrival <= Deadline(order) ? payout : payout / 2;
		}
		public int Via(int order) => _state.via[order];
		public int ReadyAt(int order) => _state.readyAt[order];

		public int BoardTown(int order)
		{
			int via = Via(order);
			OrderStatus status = Status(order);
			if (via >= 0)
			{
				if (status == OrderStatus.AtDepot || status == OrderStatus.Delivered)
					return via;

				if (status == OrderStatus.InTransit && Array.Exists(_state.trucks, truck => truck.pickup == via && truck.Carries(order)))
					return via;
			}

			return Region.Contracts[order].Origin;
		}

		public bool Accept(int order)
		{
			if (Status(order) != OrderStatus.Offered || Expired(order))
				return false;

			_state.orders[order] = OrderStatus.Accepted;
			return true;
		}

		public bool BuyTruck(int type)
		{
			if (type <= 0 || type >= Region.TruckTypes.Count || HasTruckType(type) || Cash < Region.TruckTypes[type].Price)
				return false;

			TruckSnapshot[] fleet = new TruckSnapshot[TruckCount + 1];
			Array.Copy(_state.trucks, fleet, TruckCount);
			fleet[TruckCount] = new TruckSnapshot { type = type };
			_state.cash -= Region.TruckTypes[type].Price;
			_state.trucks = fleet;
			return true;
		}

		public bool InstallColdStorage(int town)
		{
			if (!CanInstallColdStorage(town))
				return false;

			_state.cash -= ColdStoragePrice;
			if (town == Region.Home)
				_state.homeColdStorage = true;
			else
				_state.ridgeColdStorage = true;

			return true;
		}

		public bool OpenRidge()
		{
			if (!CanOpenRidge)
				return false;

			_state.cash -= DepotPrice;
			_state.ridgeDepot = true;
			return true;
		}

		public bool SetTransfer(int order, int depot)
		{
			if (Status(order) != OrderStatus.Accepted || (depot != NoTown && !CanTransferVia(order, depot)))
				return false;

			_state.via[order] = depot;
			return true;
		}

		public bool CanTransferVia(int order, int depot)
		{
			Contract contract = Region.Contracts[order];
			return HasDepot(depot) && depot != contract.Origin && depot != contract.Destination &&
			       (contract.CargoClass == CargoClass.Dry || HasColdStorage(depot));
		}

		public int StorageCapacity(int town, CargoClass cargo)
		{
			if (!HasDepot(town) || (cargo == CargoClass.Chilled && !HasColdStorage(town)))
				return 0;

			return DepotCapacity(town, cargo, DepotLevelsAt(_state, town));
		}

		public (int Stored, int Reserved) DepotStock(int town, CargoClass cargo = CargoClass.Dry)
		{
			int stored = 0;
			int reserved = 0;

			foreach (Contract contract in Region.Contracts)
			{
				if (contract.CargoClass == cargo && Via(contract.Id) == town && Status(contract.Id) == OrderStatus.AtDepot)
					stored += contract.Volume;
			}

			foreach (TruckSnapshot truck in _state.trucks)
			{
				if (!truck.Driving)
					continue;

				foreach (int order in truck.Cargo())
				{
					if (Region.Contracts[order].CargoClass != cargo)
						continue;

					if (truck.stop == town && IsUnloadingForTransfer(order, town))
						reserved += Region.Contracts[order].Volume;
					else if (Via(order) == town && IsWaitingForPickup(truck, town, Tick))
						stored += Region.Contracts[order].Volume;
				}
			}

			return (stored, reserved);
		}

		public DispatchQuote Quote(int order, int truck)
		{
			TruckSnapshot vehicle = _state.trucks[truck];
			int pickup = BoardTown(order);
			int stop = NextStop(order);
			return BuildQuote(vehicle, pickup, stop, Tick, new[] { order });
		}

		public string DispatchBlock(int order, int truck, DispatchQuote quote)
		{
			OrderStatus status = Status(order);
			TruckSnapshot vehicle = _state.trucks[truck];
			if (status != OrderStatus.Accepted && status != OrderStatus.AtDepot)
				return "Accept this contract first.";
			if (vehicle.Driving)
				return "This vehicle is on a trip.";
			if (vehicle.Line != null)
				return "Stop the regular line to dispatch this vehicle manually.";
			Contract contract = Region.Contracts[order];
			TruckType type = Region.TruckTypes[vehicle.type];
			if (!type.Supports(contract.CargoClass))
				return "Chilled freight requires a reefer.";
			if (contract.Volume > TruckCapacity(vehicle))
				return "This load exceeds vehicle capacity.";
			if (status == OrderStatus.AtDepot && ReadyAt(order) > Tick)
				return "This load is still being handled.";
			if (status == OrderStatus.Accepted && Via(order) >= 0 && FreeStorage(quote.Stop, contract.CargoClass) < contract.Volume)
				return contract.CargoClass == CargoClass.Chilled
					? "This depot has insufficient unreserved cold storage."
					: "This depot has insufficient unreserved dry storage.";
			if (Cash < quote.Cost)
				return "Insufficient cash for this trip.";
			if (PastClockLimit(quote))
				return "The simulation clock is at its limit.";

			return null;
		}

		public bool Dispatch(int order, int truck)
		{
			DispatchQuote quote = Quote(order, truck);
			if (DispatchBlock(order, truck, quote) != null)
				return false;

			Depart(_state.trucks[truck], BoardTown(order), quote, new[] { order });
			return true;
		}

		public DispatchQuote ActiveTrip(TruckSnapshot truck)
		{
			return BuildQuote(truck, truck.pickup, truck.stop, truck.departure, truck.Cargo());
		}

		public bool Advance()
		{
			if (Tick == MaxTick)
				return false;

			_state.tick++;
			bool changed = Arrive();
			return RunLines() || changed;
		}

		private bool Arrive()
		{
			bool changed = false;
			foreach (TruckSnapshot truck in _state.trucks)
			{
				if (!truck.Driving)
					continue;

				DispatchQuote trip = ActiveTrip(truck);
				if (trip.Arrival > Tick)
				{
					changed |= trip.Pickup.Ticks > 0 && truck.departure + trip.Pickup.Ticks == Tick;
					continue;
				}

				foreach (int order in truck.Cargo())
				{
					if (IsUnloadingForTransfer(order, truck.stop))
					{
						_state.readyAt[order] = NextHandlingSlot(truck.stop);
						_state.orders[order] = OrderStatus.AtDepot;
						continue;
					}

					int payout = DeliveryPayout(order, Tick);
					_state.cash += payout;
					_state.payouts[order] = payout;
					_state.orders[order] = OrderStatus.Delivered;
				}

				truck.town = truck.stop;
				truck.stop = NoTown;
				truck.pickup = NoTown;
				truck.order = -1;
				truck.extraOrders = Array.Empty<int>();
				truck.departure = 0;
				changed = true;
			}

			return changed;
		}

		private int NextHandlingSlot(int depot)
		{
			int available = Tick;
			foreach (Contract contract in Region.Contracts)
			{
				if (Via(contract.Id) == depot && Status(contract.Id) == OrderStatus.AtDepot)
					available = Math.Max(available, ReadyAt(contract.Id));
			}

			return available + HandlingTime(DepotLevelsAt(_state, depot).handling);
		}

		private void Depart(TruckSnapshot truck, int pickup, DispatchQuote quote, IReadOnlyList<int> orders)
		{
			_state.cash -= quote.Cost;
			truck.departure = Tick;
			truck.pickup = pickup;
			truck.stop = quote.Stop;
			truck.order = orders.Count > 0 ? orders[0] : -1;
			truck.extraOrders = orders.Skip(1).ToArray();
			foreach (int order in orders)
			{
				_state.orders[order] = OrderStatus.InTransit;
				_state.readyAt[order] = 0;
			}
		}

		private int NextStop(int order)
		{
			return Status(order) == OrderStatus.Accepted && Via(order) >= 0
				? Via(order)
				: Region.Contracts[order].Destination;
		}

		private bool IsUnloadingForTransfer(int order, int stop)
		{
			return Via(order) == stop && stop != Region.Contracts[order].Destination;
		}

		private int FreeStorage(int town, CargoClass cargo)
		{
			(int stored, int reserved) = DepotStock(town, cargo);
			return StorageCapacity(town, cargo) - stored - reserved;
		}

		private static bool IsWaitingForPickup(TruckSnapshot truck, int town, int tick)
		{
			return truck.pickup == town && truck.town != town &&
			       tick < truck.departure + RouteFor(truck, truck.town, truck.pickup).Ticks;
		}

		private static bool PastClockLimit(DispatchQuote quote) => quote.Arrival > MaxTick;

		private DispatchQuote BuildQuote(TruckSnapshot truck, int pickup, int stop, int departure, IEnumerable<int> orders)
		{
			Route empty = RouteFor(truck, truck.town, pickup);
			Route carrying = RouteFor(truck, pickup, stop);
			int arrival = departure + empty.Ticks + carrying.Ticks;
			int handling = 0;
			int payout = 0;

			foreach (int order in orders)
			{
				Contract contract = Region.Contracts[order];
				if (stop == contract.Destination)
					payout += DeliveryPayout(order, arrival);
				else
					handling += HandlingFee;
			}

			return new DispatchQuote(empty, carrying, departure, handling, Region.TruckTypes[truck.type].TripPremium, payout);
		}

		private static bool IsOpenDepot(int town, bool ridgeOpen) => town == Region.Home || (town == Ridge && ridgeOpen);
		private static bool IsColdOpen(int town, CompanySnapshot save)
		{
			return town == Region.Home ? save.homeColdStorage : town == Ridge && save.ridgeDepot && save.ridgeColdStorage;
		}

	}
}
