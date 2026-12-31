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
		public long Arrival { get; }
		public int Handling { get; }
		public int VehiclePremium { get; }
		public int Cost => Pickup.Cost + Delivery.Cost + Handling + VehiclePremium;
		public int Payout { get; }

		public DispatchQuote(Route pickup, Route delivery, long departure, int handling, int vehiclePremium, int payout)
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
		public const int Ridge = 2;
		public const int DepotPrice = 240;
		public const int ColdStoragePrice = 160;
		public const int HandlingFee = 20;
		public const int MaxFleet = 12;
		public const int MinInterval = 5;
		public const int MaxInterval = 60;
		internal const int NoTown = -1;

		private readonly CompanySnapshot _state;
		private readonly List<Contract> _contracts;
		private Contract[] _loadingOrder;

		public IReadOnlyList<Contract> Contracts { get; }
		private readonly TownMarkets _markets;
		private readonly Queue<TradeSale> _sales = new();

		public const int PrepaidDeliveryPayout = 100;

		public long Tick => _state.tick;
		public int Cash => _state.cash;
		public int TruckCount => _state.trucks.Length;
		public int CountTrucks(int type) => _state.trucks.Count(truck => truck.type == type);
		public bool CanBuyTruck(int type) =>
			type >= 0 && type < Region.TruckTypes.Count && TruckCount < MaxFleet && Cash >= TruckPrice(type);

		public int TruckPrice(int type)
		{
			int price = Region.TruckTypes[type].Price;
			int previousPurchases = CountTrucks(type) - (type == 0 ? 1 : 0);
			return price + (price * previousPurchases + 3) / 4;
		}
		public bool RidgeOpen => _state.ridgeDepot;
		public bool CanOpenRidge => !RidgeOpen && Cash >= DepotPrice && Array.IndexOf(_state.orders, OrderStatus.Delivered) >= 0;

		public DispatchSession(CompanySnapshot snapshot)
		{
			if (!CompanySaveRules.IsValid(snapshot))
				throw new ArgumentException("Company snapshot is invalid.", nameof(snapshot));

			_state = snapshot.Copy();
			_markets = new TownMarkets(_state);
			_contracts = new List<Contract>(Region.Contracts);
			for (int id = _contracts.Count; id < _state.orders.Length; id++)
				_contracts.Add(ContractBoard.Describe(_state, id));

			Contracts = _contracts.AsReadOnly();
			RefreshLoadingOrder();
		}

		public static CompanySnapshot NewCompany() => NewCompany(Guid.NewGuid().GetHashCode());

		public static CompanySnapshot NewCompany(int contractSeed)
		{
			CompanySnapshot company = new()
			{
				orders = new OrderStatus[Region.Contracts.Count],
				payouts = new int[Region.Contracts.Count],
				trucks = new[] { new TruckSnapshot() },
				via = DirectOrders(),
				readyAt = new long[Region.Contracts.Count]
			};
			TownMarkets.Reset(company);
			ContractBoard.Initialize(company, contractSeed);
			return company;
		}

		public CompanySnapshot Capture()
		{
			_markets.WriteTo(_state);
			return _state.Copy();
		}

		public OrderStatus Status(int order) => _state.orders[order];
		public int Payout(int order) => _state.payouts[order];
		public int RenewableGood(int order) =>
			order < Region.Contracts.Count ? -1 : _state.renewableOrders[order - Region.Contracts.Count].good;
		public TruckSnapshot Truck(int index) => _state.trucks[index].Copy();
		public bool Expired(int order) => Status(order) == OrderStatus.Offered && Tick > Deadline(order);
		public bool HasDepot(int town) => IsOpenDepot(town, RidgeOpen);
		public bool HasColdStorage(int town) => IsColdOpen(town, _state);
		public bool CanInstallColdStorage(int town) => HasDepot(town) && !HasColdStorage(town) && Cash >= ColdStoragePrice;

		public long Deadline(int order)
		{
			int authored = Region.Contracts.Count;
			if (order >= authored)
				return _state.renewableOrders[order - authored].Deadline;

			Contract contract = Contracts[order];
			return contract.Deadline + (contract.CargoClass == CargoClass.Chilled ? _state.coldOffersStart : 0);
		}

		public int DeliveryPayout(int order, long arrival)
		{
			int payout = Contracts[order].Payout;
			return arrival <= Deadline(order) ? payout : payout / 2;
		}
		public int Via(int order) => _state.via[order];
		public long ReadyAt(int order) => _state.readyAt[order];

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

			return Contracts[order].Origin;
		}

		public bool Accept(int order)
		{
			if (Status(order) != OrderStatus.Offered || Expired(order))
				return false;

			_state.orders[order] = OrderStatus.Accepted;
			int authored = Region.Contracts.Count;
			if (order >= authored)
			{
				int id = _contracts.Count;
				RenewableOrder replacement = ContractBoard.Generate(_state, Contracts[order].Origin, id);
				Array.Resize(ref _state.renewableOrders, id - authored + 1);
				_state.renewableOrders[id - authored] = replacement;
				Array.Resize(ref _state.orders, id + 1);
				Array.Resize(ref _state.payouts, id + 1);
				Array.Resize(ref _state.readyAt, id + 1);
				Array.Resize(ref _state.via, id + 1);
				_state.via[id] = NoTown;
				_contracts.Add(replacement.Describe(id));
				RefreshLoadingOrder();
			}

			return true;
		}

		public bool BuyTruck(int type)
		{
			if (!CanBuyTruck(type))
				return false;

			TruckSnapshot[] fleet = new TruckSnapshot[TruckCount + 1];
			Array.Copy(_state.trucks, fleet, TruckCount);
			fleet[TruckCount] = new TruckSnapshot { type = type };
			_state.cash -= TruckPrice(type);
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
			Contract contract = Contracts[order];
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

			foreach (Contract contract in Contracts)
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
					if (Contracts[order].CargoClass != cargo)
						continue;

					if (truck.stop == town && IsUnloadingForTransfer(order, town))
						reserved += Contracts[order].Volume;
					else if (Via(order) == town && IsWaitingForPickup(truck, town, Tick))
						stored += Contracts[order].Volume;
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

		public (int Truck, DispatchQuote Quote) PrepaidDelivery()
		{
			if (_state.trucks.Any(truck => truck.Driving))
				return (-1, null);

			int selected = -1;
			DispatchQuote cheapest = null;
			for (int index = 0; index < TruckCount; index++)
			{
				TruckSnapshot truck = _state.trucks[index];
				for (int stop = 0; stop < Region.Towns.Count; stop++)
				{
					if (stop == truck.town)
						continue;

					DispatchQuote quote = BuildQuote(truck, truck.town, stop, Tick, Array.Empty<int>());
					if (quote.Cost <= Cash)
						return (-1, null);

					if ((truck.Line == null || truck.Line.OtherStop(truck.town) == stop) &&
					    (cheapest == null || quote.Cost < cheapest.Cost))
					{
						selected = index;
						cheapest = quote;
					}
				}
			}

			return (selected, cheapest == null ? null : WithPrepayment(cheapest, Tick));
		}

		public bool SendPrepaidDelivery()
		{
			(int index, DispatchQuote quote) = PrepaidDelivery();
			if (quote == null)
				return false;

			TruckSnapshot truck = _state.trucks[index];
			Depart(truck, truck.town, quote, Array.Empty<int>());
			truck.prepaidDelivery = true;
			return true;
		}

		private static DispatchQuote WithPrepayment(DispatchQuote quote, long departure) =>
			new(quote.Pickup, quote.Delivery with { Cost = 0 }, departure, 0, 0, PrepaidDeliveryPayout);

		public bool StartLine(int truck, int destination, int interval, bool allowEmpty)
		{
			TruckSnapshot vehicle = _state.trucks[truck];
			if (vehicle.Driving || vehicle.Line != null || !CompanySaveRules.ValidTown(destination) || destination == vehicle.town ||
			    interval < MinInterval || interval > MaxInterval)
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
			Contract contract = Contracts[order];
			TruckType type = Region.TruckTypes[vehicle.type];
			if (!type.Supports(contract.CargoClass))
				return "Chilled freight requires a reefer.";
			if (contract.Volume > TruckCapacity(vehicle))
				return "This load exceeds vehicle capacity.";
			if (contract.Volume > TruckCapacity(vehicle) - TradedPallets(vehicle))
				return "Goods on board leave too little space for this load.";
			if (status == OrderStatus.AtDepot && ReadyAt(order) > Tick)
				return "This load is still being handled.";
			if (status == OrderStatus.Accepted && Via(order) >= 0 && FreeStorage(quote.Stop, contract.CargoClass) < contract.Volume)
				return contract.CargoClass == CargoClass.Chilled
					? "This depot has insufficient unreserved cold storage."
					: "This depot has insufficient unreserved dry storage.";
			if (Cash < quote.Cost)
				return "Insufficient cash for this trip.";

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

		/// <summary>Pallets of a good that wait in a town. Zero when the town does not make it.</summary>
		public int StockLeft(int town, int good) => _markets.StocksAt(town).TryGetValue(good, out TownStock stock) ? stock.Pallets : 0;

		public bool Makes(int town, int good) => _markets.StocksAt(town).ContainsKey(good);

		/// <summary>All pallets on a vehicle: contract loads that are on board and traded goods.</summary>
		public int PalletsAboard(int truck)
		{
			TruckSnapshot vehicle = _state.trucks[truck];
			int pallets = TradedPallets(vehicle);
			foreach (int order in vehicle.Cargo())
				pallets += Contracts[order].Volume;

			return pallets;
		}

		/// <summary>Previews a trade trip with one stop.</summary>
		public TradePlan PlanTrade(int truck, int destination, IReadOnlyDictionary<int, int> pallets) =>
			PlanTrip(truck, new[] { new TradeStop(destination, pallets) });

		/// <summary>
		/// Previews a trip that loads pallets in the vehicle's town and sells them at the given stops, in order. Goods
		/// already on board go along and are sold at the first stop that buys them.
		/// </summary>
		public TradePlan PlanTrip(int truck, IReadOnlyList<TradeStop> stops)
		{
			TruckSnapshot vehicle = _state.trucks[truck];
			if (vehicle.Driving)
				return Blocked("This vehicle is on a trip.");
			if (vehicle.Line != null)
				return Blocked("Stop the regular line to dispatch this vehicle manually.");
			if (stops.Count == 0)
				return Blocked("Choose another town.");

			HashSet<int> towns = new() { vehicle.town };
			foreach (TradeStop stop in stops)
			{
				if (!CompanySaveRules.ValidTown(stop.Town) || stop.Town == vehicle.town)
					return Blocked("Choose another town.");
				if (!towns.Add(stop.Town))
					return Blocked("Each town can be a stop only once.");

				foreach (int amount in stop.Pallets.Values)
				{
					if (amount < 0 || amount > TruckCapacity(vehicle))
						return Blocked(BlockText(amount < 0 ? LoadResult.Empty : LoadResult.NotEnoughSlots));
				}
			}

			List<CargoLot> order = LoadOrder(stops);
			CargoHold hold = HoldOf(vehicle);
			SendAboard(hold, stops);
			int loading = order.Sum(lot => lot.Pallets);
			TradePlan plan = PlanStops(vehicle, truck, Tick, stops.Select(stop => stop.Town), hold.Lots.Concat(order).ToList());
			string block = plan.Quote.Cost > Cash ? BlockText(LoadResult.NotEnoughCash)
				: order.Count == 0 ? null
				: BlockText(hold.Check(order, _markets.StocksAt(vehicle.town), plan.Quote.Cost, Cash));
			return plan with { Loading = loading, Free = hold.Free - loading, Block = block };
		}

		/// <summary>What a driving vehicle still has to do. Null when it is parked.</summary>
		public TradePlan ActivePlan(int truck)
		{
			TruckSnapshot vehicle = _state.trucks[truck];
			if (!vehicle.Driving)
				return null;

			if (vehicle.nextStops.Length == 0 && (vehicle.order >= 0 || vehicle.prepaidDelivery))
				return new TradePlan(ActiveTrip(vehicle), 0, TruckCapacity(vehicle) - PalletsAboard(truck), 0, TradedPallets(vehicle), null);

			return PlanStops(vehicle, truck, vehicle.departure, vehicle.RemainingStops(), HoldOf(vehicle).Lots);
		}

		private static TradePlan Blocked(string reason) => new(null, 0, 0, 0, 0, reason);

		private TradePlan PlanStops(TruckSnapshot vehicle, int truck, long departure, IEnumerable<int> towns, IReadOnlyList<CargoLot> lots)
		{
			List<StopPlan> plans = new();
			Route road = null;
			int from = vehicle.town;
			int aboard = lots.Sum(lot => lot.Pallets);
			int free = TruckCapacity(vehicle) - aboard;
			int income = 0;
			int selling = 0;
			foreach (int town in towns)
			{
				Route leg = RouteFor(vehicle, from, town);
				road = road == null ? leg : road.Then(leg);
				from = town;
				long arrival = departure + road.Ticks;
				int stopIncome = 0;
				int stopSelling = 0;
				foreach (IGrouping<int, CargoLot> goods in lots.Where(lot => lot.Stop == town).GroupBy(lot => lot.Good))
				{
					TownDemand demand = ForecastDemand(town, goods.Key, arrival, truck);
					if (demand == null)
						continue;

					int amount = goods.Sum(lot => lot.Pallets);
					stopSelling += amount;
					stopIncome += demand.Quote(amount, TradeCatalog.FindDemand(town, goods.Key).Price);
				}

				free += stopSelling;
				selling += stopSelling;
				income += stopIncome;
				plans.Add(new StopPlan(town, arrival, stopSelling, stopIncome, free));
			}

			DispatchQuote quote = new(RouteFor(vehicle, vehicle.town, vehicle.town), road, departure, 0,
				Region.TruckTypes[vehicle.type].TripPremium, income);
			return new TradePlan(quote, 0, TruckCapacity(vehicle) - aboard, selling, aboard - selling, null) { Stops = plans };
		}

		/// <summary>
		/// What the town pays for each pallet of a full vehicle on arrival. A driving vehicle uses the destination when it is
		/// one of its remaining stops, else the current stop. Empty when the town does not buy the good.
		/// </summary>
		public IReadOnlyList<PriceStep> PriceSteps(int truck, int destination, int good) => PriceSteps(truck, new[] { destination }, good);

		/// <summary>The same for the last town of a route with several stops.</summary>
		public IReadOnlyList<PriceStep> PriceSteps(int truck, IReadOnlyList<int> route, int good)
		{
			TruckSnapshot vehicle = _state.trucks[truck];
			if (vehicle.prepaidDelivery)
				return Array.Empty<PriceStep>();

			int town = route[^1];
			long arrival = Tick;
			if (vehicle.Driving)
			{
				if (!vehicle.RemainingStops().Contains(town))
					town = vehicle.stop;

				arrival = Arrivals(vehicle).First(stop => stop.Town == town).Arrival;
			}
			else
			{
				int from = vehicle.town;
				foreach (int stop in route)
				{
					if (!CompanySaveRules.ValidTown(stop) || stop == from)
						return Array.Empty<PriceStep>();

					arrival += RouteFor(vehicle, from, stop).Ticks;
					from = stop;
				}
			}

			return ForecastDemand(town, good, arrival, truck)?.Steps(TruckCapacity(vehicle), TradeCatalog.FindDemand(town, good).Price)
				?? Array.Empty<PriceStep>();
		}

		/// <summary>Sends a trade trip with one stop.</summary>
		public bool SendTrade(int truck, int destination, IReadOnlyDictionary<int, int> pallets) =>
			SendTrip(truck, new[] { new TradeStop(destination, pallets) });

		/// <summary>Loads the goods for all stops, pays the whole trip, and departs. After a rejection nothing is changed.</summary>
		public bool SendTrip(int truck, IReadOnlyList<TradeStop> stops)
		{
			TradePlan plan = PlanTrip(truck, stops);
			if (plan.Block != null)
				return false;

			TruckSnapshot vehicle = _state.trucks[truck];
			CargoHold hold = HoldOf(vehicle);
			SendAboard(hold, stops);
			List<CargoLot> order = LoadOrder(stops);
			int cash = Cash;
			if (order.Count > 0 && hold.TryLoad(order, _markets.StocksAt(vehicle.town), 0, ref cash) != LoadResult.Loaded)
				return false;

			StoreCargo(vehicle, hold);
			Depart(vehicle, vehicle.town, plan.Quote, Array.Empty<int>());
			vehicle.stop = stops[0].Town;
			vehicle.nextStops = stops.Skip(1).Select(stop => stop.Town).ToArray();
			return true;
		}

		/// <summary>What the goods of a driving vehicle should bring at all remaining stops.</summary>
		public int ExpectedSale(int truck)
		{
			TruckSnapshot vehicle = _state.trucks[truck];
			return !vehicle.Driving || vehicle.prepaidDelivery ? 0
				: PlanStops(vehicle, truck, vehicle.departure, vehicle.RemainingStops(), HoldOf(vehicle).Lots).Quote.Payout;
		}

		/// <summary>Returns the sales since the last call, oldest first.</summary>
		public bool TryTakeSale(out TradeSale sale) => _sales.TryDequeue(out sale);

		private static List<CargoLot> LoadOrder(IReadOnlyList<TradeStop> stops)
		{
			List<CargoLot> order = new();
			foreach (TradeStop stop in stops)
			{
				foreach (Good good in TradeCatalog.Goods)
				{
					if (stop.Pallets.TryGetValue(good.Id, out int amount) && amount != 0)
						order.Add(new CargoLot(good.Id, amount, stop.Town, good.CargoClass));
				}
			}

			return order;
		}

		/// <summary>Goods that wait on board go to the first stop that buys them.</summary>
		private void SendAboard(CargoHold hold, IReadOnlyList<TradeStop> stops)
		{
			foreach (CargoLot lot in hold.Lots.ToArray())
			{
				TradeStop buyer = stops.FirstOrDefault(stop => _markets.DemandFor(stop.Town, lot.Good) != null);
				if (buyer != null)
					hold.TrySend(lot.Good, lot.Stop, buyer.Town, lot.Pallets);
			}
		}

		private IEnumerable<(int Town, long Arrival)> Arrivals(TruckSnapshot truck)
		{
			long arrival = ActiveTrip(truck).Arrival;
			int from = truck.stop;
			yield return (from, arrival);
			foreach (int town in truck.nextStops)
			{
				arrival += RouteFor(truck, from, town).Ticks;
				from = town;
				yield return (town, arrival);
			}
		}

		private static string BlockText(LoadResult result) => result switch
		{
			LoadResult.Loaded => null,
			LoadResult.NeedsCooling => "Chilled freight requires a reefer.",
			LoadResult.NotEnoughStock => "The town has fewer pallets than this.",
			LoadResult.NotEnoughSlots => "This load exceeds the free slots.",
			LoadResult.NotEnoughCash => "Insufficient cash for this trip.",
			_ => "This load is not valid."
		};

		private static CargoHold HoldOf(TruckSnapshot truck)
		{
			return new CargoHold(TruckCapacity(truck), Region.TruckTypes[truck.type].Refrigerated,
				truck.cargo.Select(lot => new CargoLot(lot.good, lot.pallets, lot.stop, TradeCatalog.Goods[lot.good].CargoClass)));
		}

		private static void StoreCargo(TruckSnapshot truck, CargoHold hold)
		{
			truck.cargo = hold.Lots.Select(lot => new CargoSnapshot { good = lot.Good, pallets = lot.Pallets, stop = lot.Stop }).ToArray();
		}

		/// <summary>Demand at the arrival, after the vehicles that already are on their way and arrive earlier.</summary>
		private TownDemand ForecastDemand(int town, int good, long arrival, int truck)
		{
			TownDemand demand = _markets.DemandFor(town, good)?.Copy();
			if (demand == null)
				return null;

			List<(long Arrival, int Truck, int Pallets)> earlier = new();
			for (int index = 0; index < TruckCount; index++)
			{
				TruckSnapshot other = _state.trucks[index];
				if (index == truck || other.prepaidDelivery || !other.RemainingStops().Contains(town))
					continue;

				long otherStopArrival = Arrivals(other).First(stop => stop.Town == town).Arrival;

				foreach (CargoSnapshot lot in other.cargo)
				{
					if (lot.good == good && lot.stop == town)
						earlier.Add((otherStopArrival, index, lot.pallets));
				}
			}

			// Goods are sold before the town uses up demand in the same minute.
			earlier.Sort();
			long minute = Tick + 1;
			foreach ((long otherArrival, int index, int amount) in earlier)
			{
				if (otherArrival > arrival || (otherArrival == arrival && index > truck))
					break;

				demand.Advance(checked((int)(otherArrival - minute)));
				demand.Sell(amount, 0);
				minute = otherArrival;
			}

			demand.Advance(checked((int)(arrival - minute)));
			return demand;
		}

		private void SellCargo(int index)
		{
			TruckSnapshot truck = _state.trucks[index];
			if (truck.cargo.Length == 0)
				return;

			int income = 0;
			CargoHold hold = HoldOf(truck);
			int sold = hold.Unload(truck.stop, lot =>
			{
				TownDemand demand = _markets.DemandFor(truck.stop, lot.Good);
				if (demand == null)
					return 0;

				income += demand.Sell(lot.Pallets, TradeCatalog.FindDemand(truck.stop, lot.Good).Price);
				return lot.Pallets;
			});

			StoreCargo(truck, hold);
			if (sold == 0)
				return;

			_state.cash += income;
			_state.tradeIncome += income;
			_sales.Enqueue(new TradeSale(index, truck.stop, sold, income));
		}

		public DispatchQuote ActiveTrip(TruckSnapshot truck)
		{
			DispatchQuote quote = BuildQuote(truck, truck.pickup, truck.stop, truck.departure, truck.Cargo());
			return truck.prepaidDelivery ? WithPrepayment(quote, truck.departure) : quote;
		}

		public bool Advance()
		{
			_state.tick++;
			bool changed = Arrive();
			_markets.Advance();
			bool refreshed = RefreshOffers();
			return RunLines() || changed || refreshed;
		}

		private bool RefreshOffers()
		{
			if (DayClock.MinuteOfDay(Tick) != 0)
				return false;

			int authored = Region.Contracts.Count;
			for (int id = authored; id < _contracts.Count; id++)
			{
				if (Status(id) != OrderStatus.Offered)
					continue;

				RenewableOrder offer = ContractBoard.Generate(_state, _contracts[id].Origin, id);
				_state.renewableOrders[id - authored] = offer;
				_contracts[id] = offer.Describe(id);
			}

			RefreshLoadingOrder();
			return true;
		}

		private void RefreshLoadingOrder()
		{
			_loadingOrder = _contracts.OrderBy(contract => Deadline(contract.Id))
				.ThenBy(contract => contract.Id).ToArray();
		}

		private bool Arrive()
		{
			bool changed = false;
			for (int index = 0; index < TruckCount; index++)
			{
				TruckSnapshot truck = _state.trucks[index];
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

				if (truck.prepaidDelivery)
				{
					_state.cash += PrepaidDeliveryPayout;
					truck.prepaidDelivery = false;
				}
				else
				{
					SellCargo(index);
				}

				changed = true;
				truck.town = truck.stop;
				if (truck.nextStops.Length > 0)
				{
					// The whole trip was paid at the start, so the vehicle drives on at once.
					truck.pickup = truck.town;
					truck.stop = truck.nextStops[0];
					truck.nextStops = truck.nextStops.Skip(1).ToArray();
					truck.departure = Tick;
					continue;
				}

				truck.stop = NoTown;
				truck.pickup = NoTown;
				truck.order = -1;
				truck.extraOrders = Array.Empty<int>();
				truck.departure = 0;
				truck.tripSpeed = 0;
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

		private (DispatchQuote Quote, List<int> Loads, LineStatus Status) PlanLine(TruckSnapshot truck, long departure)
		{
			int destination = truck.line.OtherStop(truck.town);
			TruckType type = Region.TruckTypes[truck.type];
			int capacity = TruckCapacity(truck) - TradedPallets(truck);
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
			if (Cash < quote.Cost)
				return (quote, loads, LineStatus.NoCash);
			if (loads.Count == 0 && !truck.line.allowEmpty)
				return (quote, loads, blocked);

			return (quote, loads, LineStatus.Departed);
		}

		private long NextHandlingSlot(int depot)
		{
			long available = Tick;
			foreach (Contract contract in Contracts)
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
				: Contracts[order].Destination;
		}

		private bool IsUnloadingForTransfer(int order, int stop)
		{
			return Via(order) == stop && stop != Contracts[order].Destination;
		}

		private int FreeStorage(int town, CargoClass cargo)
		{
			(int stored, int reserved) = DepotStock(town, cargo);
			return StorageCapacity(town, cargo) - stored - reserved;
		}

		internal static bool IsWaitingForPickup(TruckSnapshot truck, int town, long tick)
		{
			return truck.pickup == town && truck.town != town &&
			       tick < truck.departure + RouteFor(truck, truck.town, truck.pickup).Ticks;
		}

		private DispatchQuote BuildQuote(TruckSnapshot truck, int pickup, int stop, long departure, IEnumerable<int> orders)
		{
			Route empty = RouteFor(truck, truck.town, pickup);
			Route carrying = RouteFor(truck, pickup, stop);
			long arrival = departure + empty.Ticks + carrying.Ticks;
			int handling = 0;
			int payout = 0;

			foreach (int order in orders)
			{
				Contract contract = Contracts[order];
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
