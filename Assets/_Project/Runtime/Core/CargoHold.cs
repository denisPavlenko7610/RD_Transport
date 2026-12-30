using System;
using System.Collections.Generic;

namespace RDTransport.Core
{
	public enum LoadResult { Loaded, Empty, WrongStop, NeedsCooling, NotEnoughStock, NotEnoughSlots, NotEnoughCash }

	/// <summary>Pallets of one good meant for one stop. NoStop means that the goods wait on board without a buyer.</summary>
	public sealed record CargoLot(int Good, int Pallets, int Stop, CargoClass CargoClass = CargoClass.Dry)
	{
		public const int NoStop = -1;
	}

	/// <summary>The pallet slots of one vehicle. It loads any mix of goods for several stops, all at once or not at all.</summary>
	public sealed class CargoHold
	{
		private readonly bool _refrigerated;
		private List<CargoLot> _lots = new();

		public CargoHold(int capacity, bool refrigerated, IEnumerable<CargoLot> lots = null)
		{
			if (capacity <= 0)
				throw new ArgumentOutOfRangeException(nameof(capacity));

			Capacity = capacity;
			_refrigerated = refrigerated;
			foreach (CargoLot lot in lots ?? Array.Empty<CargoLot>())
			{
				if (lot.Pallets <= 0 || lot.Pallets > Free || lot.Stop < CargoLot.NoStop || !Supports(lot.CargoClass))
					throw new ArgumentException("The cargo does not fit this vehicle.", nameof(lots));

				Merge(_lots, lot);
			}
		}

		public int Capacity { get; }
		public IReadOnlyList<CargoLot> Lots => _lots;

		public int Used
		{
			get
			{
				int used = 0;
				foreach (CargoLot lot in _lots)
					used += lot.Pallets;

				return used;
			}
		}

		public int Free => Capacity - Used;

		/// <summary>The amount that really fits: the smallest of the player's choice, the stock left, and the free slots.</summary>
		public int Fit(int wanted, TownStock stock) => Math.Max(0, Math.Min(wanted, Math.Min(stock.Pallets, Free)));

		/// <summary>The largest amount that fits.</summary>
		public int Fill(TownStock stock) => Fit(int.MaxValue, stock);

		/// <summary>
		/// Reserves the goods and pays the trip in one step. After a rejection, stock, cash, and cargo are unchanged.
		/// </summary>
		public LoadResult TryLoad(IReadOnlyList<CargoLot> order, IReadOnlyDictionary<int, TownStock> stocks, int tripCost, ref int cash)
		{
			if (tripCost < 0)
				throw new ArgumentOutOfRangeException(nameof(tripCost));

			LoadResult result = Check(order, stocks, tripCost, cash, out Dictionary<int, int> goods);
			if (result != LoadResult.Loaded)
				return result;

			foreach (KeyValuePair<int, int> good in goods)
				stocks[good.Key].TryTake(good.Value);

			foreach (CargoLot lot in order)
				Merge(_lots, lot);

			cash -= tripCost;
			return LoadResult.Loaded;
		}

		/// <summary>Tests an order without changing anything.</summary>
		public LoadResult Check(IReadOnlyList<CargoLot> order, IReadOnlyDictionary<int, TownStock> stocks, int tripCost, int cash) =>
			Check(order, stocks, tripCost, cash, out _);

		/// <summary>Free slots after each stop when every stop takes its own goods.</summary>
		public int[] FreeAfter(IReadOnlyList<int> stops)
		{
			int[] free = new int[stops.Count];
			int left = Free;
			HashSet<int> visited = new();
			for (int index = 0; index < stops.Count; index++)
			{
				if (visited.Add(stops[index]))
				{
					foreach (CargoLot lot in _lots)
					{
						if (lot.Stop == stops[index])
							left += lot.Pallets;
					}
				}

				free[index] = left;
			}

			return free;
		}

		/// <summary>
		/// Unloads the goods meant for this stop. The buyer returns how many pallets it takes, and the rest stays on board
		/// without a stop. Returns the number of unloaded pallets.
		/// </summary>
		public int Unload(int stop, Func<CargoLot, int> buyer)
		{
			if (stop < 0)
				throw new ArgumentOutOfRangeException(nameof(stop));

			List<CargoLot> kept = new();
			int unloaded = 0;
			foreach (CargoLot lot in _lots)
			{
				if (lot.Stop != stop)
				{
					Merge(kept, lot);
					continue;
				}

				int taken = Math.Clamp(buyer(lot), 0, lot.Pallets);
				unloaded += taken;
				if (taken < lot.Pallets)
					Merge(kept, lot with { Pallets = lot.Pallets - taken, Stop = CargoLot.NoStop });
			}

			_lots = kept;
			return unloaded;
		}

		/// <summary>Sends goods that already are on board to another stop.</summary>
		public bool TrySend(int good, int fromStop, int toStop, int pallets)
		{
			int index = _lots.FindIndex(lot => lot.Good == good && lot.Stop == fromStop);
			if (toStop < 0 || toStop == fromStop || index < 0 || pallets <= 0 || pallets > _lots[index].Pallets)
				return false;

			CargoLot source = _lots[index];
			if (pallets == source.Pallets)
				_lots.RemoveAt(index);
			else
				_lots[index] = source with { Pallets = source.Pallets - pallets };

			Merge(_lots, source with { Pallets = pallets, Stop = toStop });
			return true;
		}

		private LoadResult Check(IReadOnlyList<CargoLot> order, IReadOnlyDictionary<int, TownStock> stocks, int tripCost, int cash,
			out Dictionary<int, int> goods)
		{
			goods = new Dictionary<int, int>();
			if (order.Count == 0)
				return LoadResult.Empty;

			long total = 0;
			foreach (CargoLot lot in order)
			{
				if (lot.Pallets <= 0)
					return LoadResult.Empty;
				if (lot.Stop < 0)
					return LoadResult.WrongStop;
				if (!Supports(lot.CargoClass))
					return LoadResult.NeedsCooling;

				goods.TryGetValue(lot.Good, out int reserved);
				if (!stocks.TryGetValue(lot.Good, out TownStock stock) || lot.Pallets > stock.Pallets - reserved)
					return LoadResult.NotEnoughStock;

				goods[lot.Good] = reserved + lot.Pallets;
				total += lot.Pallets;
			}

			if (total > Free)
				return LoadResult.NotEnoughSlots;

			return cash < tripCost ? LoadResult.NotEnoughCash : LoadResult.Loaded;
		}

		private bool Supports(CargoClass cargo) => cargo == CargoClass.Dry || _refrigerated;

		private static void Merge(List<CargoLot> lots, CargoLot lot)
		{
			int index = lots.FindIndex(other => other.Good == lot.Good && other.Stop == lot.Stop);
			if (index < 0)
				lots.Add(lot);
			else
				lots[index] = lots[index] with { Pallets = lots[index].Pallets + lot.Pallets };
		}
	}
}
