using System;
using System.Collections.Generic;
using System.Linq;

namespace RDTransport.Core
{
	public enum GoodHandling { Standard, Chilled, Heavy, Liquid, Fragile }

	public sealed record Good(int Id, string Key, string Name, string Territory, GoodHandling Handling, int BasePrice, int Color)
	{
		public string StringKey => "good." + Key;
		public CargoClass CargoClass => Handling == GoodHandling.Chilled ? CargoClass.Chilled : CargoClass.Dry;
		public int SlotsPerPallet => Handling == GoodHandling.Heavy ? 2 : 1;
	}

	public static class GoodsCatalog
	{
		public static IReadOnlyList<Good> All { get; } = Array.AsReadOnly(new Good[]
		{
			new(0, "imports", "Packaged imports", "alder-coast", GoodHandling.Standard, 20, 0xAA7851),
			new(1, "grain", "Grain sacks", "alder-coast", GoodHandling.Standard, 24, 0xD1AA57),
			new(2, "tools", "Workshop tools", "alder-coast", GoodHandling.Standard, 28, 0x667C89),
			new(3, "paper", "Paper rolls", "alder-coast", GoodHandling.Standard, 24, 0xC9BBA2),
			new(4, "salt", "Salt", "alder-coast", GoodHandling.Standard, 28, 0xC1D0D5),
			new(5, "seafood", "Seafood", "alder-coast", GoodHandling.Chilled, 28, 0x628EAA),
			new(6, "dairy", "Dairy", "alder-coast", GoodHandling.Chilled, 28, 0xF0E6CB),
			new(7, "produce", "Fresh produce", "alder-coast", GoodHandling.Chilled, 28, 0x72944C),
			new(8, "lumber", "Lumber", "frostfjord", GoodHandling.Standard, 30, 0x815A39),
			new(9, "wool", "Wool", "frostfjord", GoodHandling.Standard, 36, 0xB7AAA0),
			new(10, "berries", "Berries", "frostfjord", GoodHandling.Chilled, 38, 0x924C79),
			new(11, "skis", "Skis", "frostfjord", GoodHandling.Standard, 50, 0x627EAC),
			new(12, "ore", "Iron ore", "frostfjord", GoodHandling.Heavy, 58, 0x6D7480),
			new(13, "ice", "Ice blocks", "frostfjord", GoodHandling.Chilled, 44, 0x9BD4EC),
			new(14, "herring", "Herring barrels", "frostfjord", GoodHandling.Chilled, 46, 0x486F85),
			new(15, "stove", "Stoves", "frostfjord", GoodHandling.Standard, 64, 0x6E5E59),
			new(16, "ceramics", "Ceramics", "sunstone-canyon", GoodHandling.Fragile, 55, 0xC18463),
			new(17, "copper", "Copper ingots", "sunstone-canyon", GoodHandling.Heavy, 70, 0xB87543),
			new(18, "oil", "Oil", "sunstone-canyon", GoodHandling.Liquid, 62, 0x514940),
			new(19, "spices", "Spices", "sunstone-canyon", GoodHandling.Standard, 56, 0xB15E46),
			new(20, "dates", "Dates", "sunstone-canyon", GoodHandling.Standard, 46, 0xAD794E),
			new(21, "crystals", "Crystals", "sunstone-canyon", GoodHandling.Fragile, 80, 0x8A72AA),
			new(22, "carpets", "Carpets", "sunstone-canyon", GoodHandling.Standard, 72, 0xB28360),
			new(23, "solar", "Solar panels", "sunstone-canyon", GoodHandling.Fragile, 90, 0x405C91),
			new(24, "rice", "Rice", "emerald-delta", GoodHandling.Standard, 52, 0xDCD2AD),
			new(25, "bananas", "Bananas", "emerald-delta", GoodHandling.Chilled, 56, 0xCFB744),
			new(26, "coconuts", "Coconuts", "emerald-delta", GoodHandling.Standard, 60, 0x836045),
			new(27, "tea", "Tea", "emerald-delta", GoodHandling.Standard, 72, 0x648B55),
			new(28, "silk", "Silk", "emerald-delta", GoodHandling.Standard, 86, 0xA36795),
			new(29, "bamboo", "Bamboo", "emerald-delta", GoodHandling.Standard, 58, 0x88A763),
			new(30, "pearls", "Pearls", "emerald-delta", GoodHandling.Standard, 104, 0xE2D5CE),
			new(31, "lanterns", "Lanterns", "emerald-delta", GoodHandling.Fragile, 82, 0xD58F42),
			new(32, "glass", "Glass", "metro-bay", GoodHandling.Fragile, 72, 0x83B4C3),
			new(33, "machine", "Machine parts", "metro-bay", GoodHandling.Heavy, 95, 0x626F81),
			new(34, "electronics", "Electronics", "metro-bay", GoodHandling.Fragile, 110, 0x407E74),
			new(35, "medicine", "Medicine", "metro-bay", GoodHandling.Chilled, 116, 0xC6787F),
			new(36, "robots", "Robots", "metro-bay", GoodHandling.Standard, 125, 0x6C778F),
			new(37, "sofa", "Sofas", "metro-bay", GoodHandling.Standard, 88, 0x976A59),
			new(38, "batteries", "Batteries", "metro-bay", GoodHandling.Standard, 106, 0x50794F),
			new(39, "fashion", "Clothing", "metro-bay", GoodHandling.Standard, 84, 0x826494),
		});

		public static IReadOnlyList<Good> AlderCoast { get; } =
			Array.AsReadOnly(All.Where(good => good.Territory == Region.AlderCoast).ToArray());
	}
}
