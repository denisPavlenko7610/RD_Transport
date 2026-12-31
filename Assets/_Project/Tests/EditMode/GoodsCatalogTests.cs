using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using RDTransport.Core;

namespace RDTransport.Tests
{
	public sealed class GoodsCatalogTests
	{
		[Test]
		public void MatchesDesignTerritoriesAndLocalizationRows()
		{
			string[] design = File.ReadAllLines(Path.Combine(UnityEngine.Application.dataPath, "../docs/GDD.md"));
			string[] strings = File.ReadAllLines(Path.Combine(UnityEngine.Application.dataPath, "_Project/Localization/Strings.csv"));
			string[] goodsRows = strings.Where(line => line.StartsWith("good.", StringComparison.Ordinal)).ToArray();
			Assert.That(GoodsCatalog.All.Select(good => good.StringKey), Is.EqualTo(goodsRows.Select(row => row.Split(',')[0])));
			Assert.That(GoodsCatalog.All.Select(good => good.Id), Is.EqualTo(Enumerable.Range(0, 40)));

			foreach (IGrouping<string, Good> territory in GoodsCatalog.All.GroupBy(good => good.Territory))
			{
				string title = territory.Key.Replace('-', ' ');
				string row = design.Single(line => line.StartsWith($"| {title} |", StringComparison.OrdinalIgnoreCase) &&
				                                     line.Split('|')[2].Contains(','));
				string[] designGoods = row.Split('|')[2].Split(',').Select(name => name.Trim()).ToArray();
				Assert.That(territory.Select(DesignName), Is.EqualTo(designGoods).IgnoreCase);

				string[][] handling = row.Split('|')[3].TrimEnd(' ', '.').Split(';')
					.Select(clause => clause.Split(':')).ToArray();
				foreach (Good good in territory)
				{
					Assert.That(goodsRows[good.Id].Split(',')[1], Is.EqualTo(good.Name));
					Assert.That(good.BasePrice, Is.Positive);
					Assert.That(good.Color, Is.InRange(1, 0xffffff));
					string[] rule = handling.SingleOrDefault(clause => clause[0].Split(',').Any(name =>
						string.Equals(name.Trim(), HandlingName(good), StringComparison.OrdinalIgnoreCase)));
					GoodHandling expected = rule == null ? GoodHandling.Standard : Enum.Parse<GoodHandling>(rule[1].Trim(), true);
					Assert.That(good.Handling, Is.EqualTo(expected), good.StringKey);
					Assert.That(good.SlotsPerPallet, Is.EqualTo(expected == GoodHandling.Heavy ? 2 : 1));
				}
			}
		}

		private static string HandlingName(Good good) => good.Key switch
		{
			"produce" or "ore" or "ice" or "herring" or "copper" => good.Key,
			_ => good.Name
		};

		private static string DesignName(Good good) => good.Key switch
		{
			"grain" => "grain",
			"tools" => "tools",
			"paper" => "paper",
			_ => good.Name
		};
	}
}
