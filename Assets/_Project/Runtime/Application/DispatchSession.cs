using System;
using System.Collections.Generic;
using System.Linq;
using RDTransport.Core;
using static RDTransport.Application.UpgradeRules;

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

	public sealed class DispatchSession
	{
		public const int MaxTick = 1_000_000;
		public const int Ridge = 2;
		public const int DepotPrice = 240;
		public const int ColdStoragePrice = 160;
		public const int HandlingFee = 20;
		public const int MaxFleet = 12;
		public const int MinInterval = 5;
		public const int MaxInterval = 60;
		internal const int NoTown = -1;

		private readonly CompanySnapshot _state;
		private readonly Contract[] _loadingOrder;

		public int Tick => _state.tick;
		public int Cash => _state.cash;
		public int TruckCount => _state.trucks.Length;
		public int CountTrucks(int type) => _state.trucks.Count(truck => truck.type == type);
		public bool CanBuyTruck(int type) => type > 0 && type < Region.TruckTypes.Count && TruckCount < MaxFleet && Cash >= Region.TruckTypes[type].Price;
		public bool RidgeOpen => _state.ridgeDepot;
		public bool CanOpenRidge => !RidgeOpen && Cash >= DepotPrice && Array.IndexOf(_state.orders, OrderStatus.Delivered) >= 0;

		public DispatchSession(CompanySnapshot snapshot)
		{
			if (!CompanySaveRules.IsValid(snapshot))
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
			if (!CanBuyTruck(type))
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

		public UpgradeOffer DepotOffer(int town, DepotUpgrade kind)
		{
			DepotLevels levels = DepotLevelsAt(_state, town);
			bool open = HasDepot(town);
			bool available = open && (kind != DepotUpgrade.ColdStorage || HasColdStorage(town));
			int dry = StorageCapacity(town, CargoClass.Dry);
			int cold = StorageCapacity(town, CargoClass.Chilled);
			int handling = HandlingTime(levels.handling);
			return kind switch
			{
				DepotUpgrade.DryStorage => Offer(levels.dry, dry, dry + DryPalletsPerLevel, 140, available),
				DepotUpgrade.ColdStorage => Offer(levels.cold, cold, cold + ColdPalletsPerLevel, 170, available),
				DepotUpgrade.Handling => Offer(levels.handling, handling, handling - 1, 180, available),
				_ => throw new ArgumentOutOfRangeException(nameof(kind))
			};
		}

		public UpgradeOffer TruckOffer(int index, TruckUpgrade kind)
		{
			TruckSnapshot truck = _state.trucks[index];
			int capacity = TruckCapacity(truck);
			int speed = SpeedPercent(truck.type, truck.upgrades.speed);
			int nextSpeed = SpeedPercent(truck.type, truck.upgrades.speed + 1);
			int economy = RoadCostPercent(truck.type, truck.upgrades.economy);
			int nextEconomy = RoadCostPercent(truck.type, truck.upgrades.economy + 1);
			bool parked = !truck.Driving;
			return kind switch
			{
				TruckUpgrade.Capacity => Offer(truck.upgrades.capacity, capacity, capacity + TruckPalletsPerLevel, 140, parked),
				TruckUpgrade.Speed => Offer(truck.upgrades.speed, speed, nextSpeed, 150, parked),
				TruckUpgrade.Economy => Offer(truck.upgrades.economy, economy, nextEconomy, 130, parked),
				_ => throw new ArgumentOutOfRangeException(nameof(kind))
			};
		}

		public bool UpgradeDepot(int town, DepotUpgrade kind)
		{
			UpgradeOffer offer = DepotOffer(town, kind);
			if (!offer.Available)
				return false;

			DepotLevels levels = DepotLevelsAt(_state, town);
			switch (kind)
			{
				case DepotUpgrade.DryStorage: levels.dry++; break;
				case DepotUpgrade.ColdStorage: levels.cold++; break;
				case DepotUpgrade.Handling: levels.handling++; break;
			}

			if (town == Ridge)
				_state.ridgeUpgrades = levels;
			else
				_state.alderUpgrades = levels;

			_state.cash -= offer.Price;
			return true;
		}

		public bool UpgradeTruck(int index, TruckUpgrade kind)
		{
			UpgradeOffer offer = TruckOffer(index, kind);
			if (!offer.Available)
				return false;

			TruckSnapshot truck = _state.trucks[index];
			switch (kind)
			{
				case TruckUpgrade.Capacity: truck.upgrades.capacity++; break;
				case TruckUpgrade.Speed: truck.upgrades.speed++; break;
				case TruckUpgrade.Economy: truck.upgrades.economy++; break;
			}

			_state.cash -= offer.Price;
			return true;
		}

		private UpgradeOffer Offer(int level, int current, int next, int basePrice, bool eligible)
		{
			int price = basePrice * (level + 1);
			return new UpgradeOffer(level, current, next, price, eligible && level < MaxLevel && Cash >= price);
		}

		public bool StartLine(int truck, int destination, int interval, bool allowEmpty)
		{
			TruckSnapshot vehicle = _state.trucks[truck];
			if (vehicle.Driving || vehicle.Line != null || !CompanySaveRules.ValidTown(destination) || destination == vehicle.town ||
			    interval < MinInterval || interval > MaxInterval || Tick == MaxTick)
				return false;

			vehicle.line = new LineSnapshot
			{
				enabled = true,
				first = vehicle.town,
				second = destination,
				interval = interval,
				allowEmpty = allowEmpty,
				nextDeparture = Tick + 1
			};
			return true;
		}

		public bool StopLine(int truck)
		{
			TruckSnapshot vehicle = _state.trucks[truck];
			if (vehicle.Line == null)
				return false;

			vehicle.line = new LineSnapshot();
			return true;
		}

		public (DispatchQuote Quote, int Loads, LineStatus Status) PreviewLine(int truck)
		{
			TruckSnapshot vehicle = _state.trucks[truck];
			if (vehicle.Driving)
				return (null, 0, LineStatus.TruckBusy);

			LineSnapshot line = vehicle.Line;
			if (line == null)
				return (null, 0, LineStatus.Scheduled);

			(DispatchQuote quote, List<int> loads, LineStatus status) = PlanLine(vehicle, line.nextDeparture);
			return (quote, loads.Count, status);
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
				truck.tripSpeed = 0;
				changed = true;
			}

			return changed;
		}

		private bool RunLines()
		{
			bool changed = false;
			foreach (TruckSnapshot truck in _state.trucks)
			{
				LineSnapshot line = truck.Line;
				if (line == null || line.nextDeparture > Tick)
					continue;

				line.nextDeparture += line.interval;
				changed = true;
				if (truck.Driving)
				{
					line.status = LineStatus.TruckBusy;
					continue;
				}

				(DispatchQuote quote, List<int> loads, LineStatus status) = PlanLine(truck, Tick);
				line.status = status;
				if (status == LineStatus.Departed)
					Depart(truck, truck.town, quote, loads);
			}

			return changed;
		}

		private (DispatchQuote Quote, List<int> Loads, LineStatus Status) PlanLine(TruckSnapshot truck, int departure)
		{
			int destination = truck.line.OtherStop(truck.town);
			TruckType type = Region.TruckTypes[truck.type];
			int capacity = TruckCapacity(truck);
			int dryStorage = FreeStorage(destination, CargoClass.Dry);
			int coldStorage = FreeStorage(destination, CargoClass.Chilled);
			List<int> loads = new();
			int budget = Cash - RouteFor(truck, truck.town, destination).Cost - type.TripPremium;
			LineStatus blocked = LineStatus.NoFreight;

			foreach (Contract contract in _loadingOrder)
			{
				int order = contract.Id;
				OrderStatus status = Status(order);
				if ((status != OrderStatus.Accepted && status != OrderStatus.AtDepot) ||
				    BoardTown(order) != truck.town || NextStop(order) != destination ||
				    ReadyAt(order) > departure || contract.Volume > capacity)
					continue;

				if (!type.Supports(contract.CargoClass))
				{
					if (blocked == LineStatus.NoFreight)
						blocked = LineStatus.ReeferRequired;

					continue;
				}

				if (destination != contract.Destination)
				{
					bool chilled = contract.CargoClass == CargoClass.Chilled;
					if (contract.Volume > (chilled ? coldStorage : dryStorage))
					{
						if (chilled && blocked == LineStatus.NoFreight)
							blocked = LineStatus.ColdStorageFull;

						continue;
					}

					if (budget < HandlingFee)
					{
						if (blocked == LineStatus.NoFreight)
							blocked = LineStatus.NoCash;

						continue;
					}

					if (chilled)
						coldStorage -= contract.Volume;
					else
						dryStorage -= contract.Volume;

					budget -= HandlingFee;
				}

				capacity -= contract.Volume;
				loads.Add(order);
			}

			DispatchQuote quote = BuildQuote(truck, truck.town, destination, departure, loads);
			if (PastClockLimit(quote))
				return (quote, loads, LineStatus.ClockLimit);
			if (Cash < quote.Cost)
				return (quote, loads, LineStatus.NoCash);
			if (loads.Count == 0 && !truck.line.allowEmpty)
				return (quote, loads, blocked);

			return (quote, loads, LineStatus.Departed);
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
			truck.tripSpeed = TripSpeed(truck);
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

		internal static bool IsWaitingForPickup(TruckSnapshot truck, int town, int tick)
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

		private static int[] DirectOrders()
		{
			int[] values = new int[Region.Contracts.Count];
			Array.Fill(values, NoTown);
			return values;
		}
	}
}
