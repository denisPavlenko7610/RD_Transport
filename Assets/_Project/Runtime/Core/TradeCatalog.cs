using System;
using System.Collections.Generic;

namespace RDTransport.Core
{
	/// <summary>A kind of goods. Key is the string key without its "good." prefix.</summary>
	public sealed record Good(int Id, string Key, string Name, CargoClass CargoClass = CargoClass.Dry);

	/// <summary>A good that a town makes, and the stock of a new company.</summary>
	public sealed record Supply(int Town, int Good, Production Production, int StartPallets);

	/// <summary>A good that a town buys, with the full price of one pallet.</summary>
	public sealed record Demand(int Town, int Good, int Price, Consumption Consumption);

	/// <summary>Goods, producers, and buyers of Alder Coast. All figures are start values.
	/// Every pair of towns has dry freight both ways. BalanceTests measures every truck on every route.</summary>
	public static class TradeCatalog
	{
		private static readonly Production Large = new(40, 2);
		private static readonly Production Medium = new(24, 4);
		private static readonly Production Small = new(16, 6);
		private static readonly Consumption Bulk = new(20, 2, 2);
		private static readonly Consumption Regular = new(10, 4, 4);
		private static readonly Consumption Niche = new(5, 6, 8);

		public static IReadOnlyList<Good> Goods { get; } = Array.AsReadOnly(new Good[]
		{
			new(0, "imports", "Packaged imports"),
			new(1, "grain", "Grain sacks"),
			new(2, "tools", "Workshop tools"),
			new(3, "paper", "Paper rolls"),
			new(4, "salt", "Salt"),
			new(5, "seafood", "Seafood", CargoClass.Chilled),
			new(6, "dairy", "Dairy", CargoClass.Chilled),
			new(7, "produce", "Fresh produce", CargoClass.Chilled)
		});

		public static IReadOnlyList<Supply> Supplies { get; } = Array.AsReadOnly(new Supply[]
		{
			new(0, 0, Large, 18), new(0, 5, Large, 24),
			new(1, 1, Large, 24), new(1, 3, Small, 10), new(1, 6, Small, 10),
			new(2, 1, Medium, 14), new(2, 2, Medium, 14), new(2, 7, Large, 24),
			new(3, 2, Medium, 14), new(3, 3, Large, 24), new(3, 7, Small, 10),
			new(4, 2, Large, 24), new(4, 4, Large, 24), new(4, 6, Small, 10),
			new(5, 1, Small, 10), new(5, 4, Large, 24), new(5, 5, Small, 10)
		});

		public static IReadOnlyList<Demand> Demands { get; } = Array.AsReadOnly(new Demand[]
		{
			new(0, 1, 23, Niche), new(0, 2, 32, Niche), new(0, 3, 38, Niche), new(0, 4, 40, Bulk), new(0, 6, 28, Regular), new(0, 7, 28, Niche),
			new(1, 0, 20, Bulk), new(1, 2, 36, Regular), new(1, 4, 40, Bulk), new(1, 5, 28, Bulk), new(1, 7, 28, Regular),
			new(2, 0, 20, Bulk), new(2, 3, 20, Regular), new(2, 4, 28, Bulk), new(2, 5, 28, Niche), new(2, 6, 28, Bulk),
			new(3, 0, 28, Regular), new(3, 1, 20, Bulk), new(3, 4, 20, Bulk), new(3, 5, 32, Niche), new(3, 6, 28, Bulk),
			new(4, 0, 35, Bulk), new(4, 1, 21, Bulk), new(4, 3, 20, Bulk), new(4, 5, 28, Bulk), new(4, 7, 28, Bulk),
			new(5, 0, 27, Niche), new(5, 2, 28, Bulk), new(5, 3, 42, Bulk), new(5, 6, 28, Niche), new(5, 7, 28, Regular)
		});

		/// <summary>The buyer's entry, or null when the town does not buy the good.</summary>
		public static Demand FindDemand(int town, int good)
		{
			foreach (Demand demand in Demands)
			{
				if (demand.Town == town && demand.Good == good)
					return demand;
			}

			return null;
		}
	}
}
