using System;
using System.Collections.Generic;
using RDTransport.Core;

namespace RDTransport.Application
{
	public enum OrderStatus { Offered, Accepted, InTransit, Delivered, AtDepot }
	public enum LineStatus { Scheduled, Departed, NoFreight, NoCash, TruckBusy, ClockLimit, ReeferRequired, ColdStorageFull }

	[Serializable]
	public sealed class CompanySnapshot
	{
		public const int CurrentVersion = 4;
		public const int StartingCash = 700;
		public int version = CurrentVersion;
		public int cash = StartingCash;
		public int tick;
		public OrderStatus[] orders;
		public int[] payouts;
		public TruckSnapshot[] trucks;
		public bool ridgeDepot;
		public bool homeColdStorage;
		public bool ridgeColdStorage;
		public int coldOffersStart;
		public int[] via;
		public int[] readyAt;
		public DepotLevels alderUpgrades;
		public DepotLevels ridgeUpgrades;

		public CompanySnapshot Copy()
		{
			return new CompanySnapshot
			{
				version = version,
				cash = cash,
				tick = tick,
				orders = (OrderStatus[])orders.Clone(),
				payouts = (int[])payouts.Clone(),
				trucks = Array.ConvertAll(trucks, truck => truck.Copy()),
				ridgeDepot = ridgeDepot,
				homeColdStorage = homeColdStorage,
				ridgeColdStorage = ridgeColdStorage,
				coldOffersStart = coldOffersStart,
				via = (int[])via.Clone(),
				readyAt = (int[])readyAt.Clone(),
				alderUpgrades = alderUpgrades,
				ridgeUpgrades = ridgeUpgrades
			};
		}
	}

	[Serializable]
	public sealed class TruckSnapshot
	{
		public int type;
		public int town = Region.Home;
		public int order = -1;
		public int departure;
		public int pickup = -1;
		public int stop = -1;
		public int tripSpeed;
		public int[] extraOrders = Array.Empty<int>();
		public LineSnapshot line = new();
		public TruckLevels upgrades;

		public bool Driving => stop >= 0;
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
		public int nextDeparture;
		public LineStatus status;

		public int OtherStop(int town) => town == first ? second : first;
		public bool HasStop(int town) => town == first || town == second;
		public LineSnapshot Copy() => (LineSnapshot)MemberwiseClone();
	}
}
