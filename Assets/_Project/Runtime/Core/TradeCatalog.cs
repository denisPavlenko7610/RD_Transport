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

	/// <summary>Goods, producers, and buyers of Alder Coast. All figures are start values.</summary>
	public static class TradeCatalog
	{
		private static readonly Production Common = new(24, 5);
		private static readonly Production Scarce = new(16, 8);
		private static readonly Consumption Buyer = new(8, 7, 5);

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
			new(0, 0, Common, 18), new(0, 5, Scarce, 8),
			new(1, 1, Common, 12), new(1, 6, Scarce, 8),
			new(2, 2, Common, 12), new(2, 7, Scarce, 8),
			new(3, 3, Common, 12), new(3, 1, Common, 12),
			new(4, 2, Common, 12), new(4, 6, Scarce, 8),
			new(5, 4, Common, 12), new(5, 5, Scarce, 8)
		});

		public static IReadOnlyList<Demand> Demands { get; } = Array.AsReadOnly(new Demand[]
		{
			new(0, 1, 31, Buyer), new(0, 2, 29, Buyer), new(0, 3, 50, Buyer), new(0, 4, 54, Buyer), new(0, 6, 35, Buyer), new(0, 7, 29, Buyer),
			new(1, 0, 32, Buyer), new(1, 2, 26, Buyer), new(1, 3, 40, Buyer), new(1, 4, 51, Buyer), new(1, 5, 36, Buyer),
			new(2, 0, 27, Buyer), new(2, 1, 23, Buyer), new(2, 3, 29, Buyer), new(2, 4, 33, Buyer), new(2, 6, 27, Buyer),
			new(3, 0, 50, Buyer), new(3, 2, 29, Buyer), new(3, 4, 44, Buyer), new(3, 5, 49, Buyer), new(3, 6, 30, Buyer),
			new(4, 0, 55, Buyer), new(4, 1, 26, Buyer), new(4, 3, 27, Buyer), new(4, 4, 23, Buyer), new(4, 5, 28, Buyer), new(4, 7, 36, Buyer),
			new(5, 0, 55, Buyer), new(5, 1, 44, Buyer), new(5, 2, 26, Buyer), new(5, 3, 45, Buyer), new(5, 6, 27, Buyer), new(5, 7, 36, Buyer)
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
