using System;
using System.Collections.Generic;
using RDTransport.Core;

namespace RDTransport.Application
{
	public enum OrderStatus { Offered, Accepted, InTransit, Delivered, AtDepot }
	public enum LineStatus { Scheduled, Departed, NoFreight, NoCash, TruckBusy, ReeferRequired = 6, ColdStorageFull }

	[Serializable]
	public sealed class CompanySnapshot
	{
		public const int CurrentVersion = 6;
		public const int StartingCash = 700;
		public int version = CurrentVersion;
		public string territoryId = Region.AlderCoast;
		public int cash = StartingCash;
		public long tick;
		public int contractSeed;
		public RenewableOrder[] renewableOrders;
		public OrderStatus[] orders;
		public int[] payouts;
		public TruckSnapshot[] trucks;
		public bool ridgeDepot;
		public bool homeColdStorage;
		public bool ridgeColdStorage;
		public long coldOffersStart;
		public int[] via;
		public long[] readyAt;
		public DepotLevels alderUpgrades;
		public DepotLevels ridgeUpgrades;
		public StockSnapshot[] stocks;
		public DemandSnapshot[] demands;

		/// <summary>All income from sold goods, so that a load can check the cash.</summary>
		public int tradeIncome;

		public CompanySnapshot Copy()
		{
			return new CompanySnapshot
			{
				version = version,
				territoryId = territoryId,
				cash = cash,
				tick = tick,
				contractSeed = contractSeed,
				renewableOrders = (RenewableOrder[])renewableOrders.Clone(),
				orders = (OrderStatus[])orders.Clone(),
				payouts = (int[])payouts.Clone(),
				trucks = Array.ConvertAll(trucks, truck => truck.Copy()),
				ridgeDepot = ridgeDepot,
				homeColdStorage = homeColdStorage,
				ridgeColdStorage = ridgeColdStorage,
				coldOffersStart = coldOffersStart,
				via = (int[])via.Clone(),
				readyAt = (long[])readyAt.Clone(),
				alderUpgrades = alderUpgrades,
				ridgeUpgrades = ridgeUpgrades,
				stocks = (StockSnapshot[])stocks.Clone(),
				demands = (DemandSnapshot[])demands.Clone(),
				tradeIncome = tradeIncome
			};
		}
	}

	/// <summary>Stock of one good in the town that makes it.</summary>
	[Serializable]
	public struct StockSnapshot
	{
		public int town;
		public int good;
		public int pallets;
		public int progress;
	}

	/// <summary>Recent sales of one good in a town that buys it.</summary>
	[Serializable]
	public struct DemandSnapshot
	{
		public int town;
		public int good;
		public int sold;
		public int progress;
	}

	/// <summary>Traded pallets on a vehicle. Stop is -1 while they wait on board without a buyer.</summary>
	[Serializable]
	public struct CargoSnapshot
	{
		public int good;
		public int pallets;
		public int stop;
	}

	[Serializable]
	public sealed class TruckSnapshot
	{
		public int type;
		public int town = Region.Home;
		public int order = -1;
		public long departure;
		public int pickup = -1;
		public int stop = -1;

		/// <summary>Stops of a trade trip after the current one, in order.</summary>
		public int[] nextStops = Array.Empty<int>();
		public int tripSpeed;
		public bool prepaidDelivery;
		public int[] extraOrders = Array.Empty<int>();
		public LineSnapshot line = new();
		public TruckLevels upgrades;
		public CargoSnapshot[] cargo = Array.Empty<CargoSnapshot>();

		public bool Driving => stop >= 0;

		/// <summary>The current stop and the ones after it. Empty while parked.</summary>
		public IEnumerable<int> RemainingStops()
		{
			if (!Driving)
				yield break;

			yield return stop;
			foreach (int town in nextStops)
				yield return town;
		}

		public LineSnapshot Line => line is { enabled: true } ? line : null;

		public IEnumerable<int> Cargo()
		{
			if (order >= 0)
				yield return order;

			foreach (int item in extraOrders)
				yield return item;
		}

		public bool Carries(int id) => order == id || Array.IndexOf(extraOrders, id) >= 0;

		public TruckSnapshot Copy()
		{
			TruckSnapshot copy = (TruckSnapshot)MemberwiseClone();
			copy.extraOrders = (int[])extraOrders.Clone();
			copy.nextStops = (int[])nextStops.Clone();
			copy.cargo = (CargoSnapshot[])cargo.Clone();
			copy.line = line?.Copy() ?? new LineSnapshot();
			return copy;
		}
	}

	[Serializable]
	public sealed class LineSnapshot
	{
		public bool enabled;
		public int first;
		public int second;
		public int interval;
		public bool allowEmpty;
		public long nextDeparture;
		public LineStatus status;

		public int OtherStop(int town) => town == first ? second : first;
		public bool HasStop(int town) => town == first || town == second;
		public LineSnapshot Copy() => (LineSnapshot)MemberwiseClone();
	}
}
