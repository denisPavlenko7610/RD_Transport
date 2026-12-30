using System;
using NUnit.Framework;
using RDTransport.Core;

namespace RDTransport.Tests
{
	public sealed class TownMarketTests
	{
		private static readonly Production Grain = new(18, 7);
		private static readonly Consumption Tools = new(4, 5, 8);

		[Test]
		public void StockStopsAtTheCapAndProductionWaitsUntilGoodsAreTaken()
		{
			TownStock stock = new(Grain);
			Assert.That(stock.Advance(6), Is.Zero);
			Assert.That(stock.Advance(1), Is.EqualTo(1));
			Assert.That(stock.Advance(int.MaxValue), Is.EqualTo(17));
			Assert.That((stock.Pallets, stock.Progress), Is.EqualTo((18, 0)));
			Assert.That(stock.Advance(100), Is.Zero);

			Assert.That(stock.TryTake(1), Is.True);
			Assert.That(stock.Advance(6), Is.Zero);
			Assert.That(stock.Advance(1), Is.EqualTo(1));
		}

		[TestCase(0)]
		[TestCase(-1)]
		[TestCase(6)]
		public void RejectedTakeLeavesTheStockUnchanged(int pallets)
		{
			TownStock stock = new(Grain, 5, 3);
			Assert.That(stock.TryTake(pallets), Is.False);
			Assert.That((stock.Pallets, stock.Progress), Is.EqualTo((5, 3)));
		}

		[Test]
		public void EveryProducedPalletIsInStockOrTaken()
		{
			TownStock stock = new(Grain, 5, 3);
			Random random = new(7);
			int produced = 5;
			int taken = 0;
			for (int step = 0; step < 2000; step++)
			{
				produced += stock.Advance(random.Next(0, 40));
				int pallets = random.Next(0, 12);
				if (stock.TryTake(pallets))
					taken += pallets;

				Assert.That(stock.Pallets, Is.InRange(0, Grain.Cap));
				Assert.That(stock.Pallets + taken, Is.EqualTo(produced));
			}

			Assert.That(taken, Is.GreaterThan(100));
		}

		[Test]
		public void PriceStepsDownAfterDemandIsMetAndNeverPassesTheFloor()
		{
			TownDemand demand = new(Tools);
			int[] expected = { 100, 100, 100, 100, 92, 84, 76, 68, 60, 52, 44, 40, 40 };
			for (int pallet = 0; pallet < expected.Length; pallet++)
				Assert.That(demand.PricePercent(pallet), Is.EqualTo(expected[pallet]), $"pallet {pallet}");

			Assert.That(demand.PricePercent(int.MaxValue), Is.EqualTo(Consumption.FloorPercent));
			demand.Sell(500, 50);
			Assert.That(demand.PricePercent(), Is.EqualTo(Consumption.FloorPercent));
			Assert.That(demand.Remaining, Is.Zero);
			Assert.That(demand.Sold, Is.EqualTo(Tools.SaturatedAt));
			demand.Advance(Tools.TicksPerPallet);
			Assert.That(demand.PricePercent(), Is.EqualTo(44));
		}

		[Test]
		public void SaleMatchesItsQuoteAndSplittingItDoesNotChangeTheIncome()
		{
			for (int pallets = 0; pallets <= 30; pallets++)
			{
				TownDemand whole = new(Tools, 2);
				TownDemand split = new(Tools, 2);
				int quote = whole.Quote(pallets, 53);
				Assert.That(whole.Sold, Is.EqualTo(2));
				int income = 0;
				for (int pallet = 0; pallet < pallets; pallet++)
					income += split.Sell(1, 53);

				Assert.That(whole.Sell(pallets, 53), Is.EqualTo(quote));
				Assert.That(income, Is.EqualTo(quote));
				Assert.That(split.Sold, Is.EqualTo(whole.Sold));
			}
		}

		[Test]
		public void DemandRecoversWithTimeAndStopsAtFull()
		{
			TownDemand demand = new(Tools);
			demand.Sell(6, 50);
			demand.Advance(14);
			Assert.That((demand.Sold, demand.Progress, demand.Remaining), Is.EqualTo((4, 4, 0)));
			demand.Advance(1);
			Assert.That(demand.Remaining, Is.EqualTo(1));
			demand.Advance(int.MaxValue);
			Assert.That((demand.Sold, demand.Progress, demand.Remaining), Is.EqualTo((0, 0, 4)));
		}

		[Test]
		public void OneLongAdvanceEqualsManyShortOnes()
		{
			for (int ticks = 0; ticks <= 150; ticks++)
			{
				TownStock longStock = new(Grain, 2, 3);
				TownStock shortStock = new(Grain, 2, 3);
				TownDemand longDemand = new(Tools, 9, 2);
				TownDemand shortDemand = new(Tools, 9, 2);
				longStock.Advance(ticks);
				longDemand.Advance(ticks);
				for (int tick = 0; tick < ticks; tick++)
				{
					shortStock.Advance(1);
					shortDemand.Advance(1);
				}

				Assert.That((longStock.Pallets, longStock.Progress), Is.EqualTo((shortStock.Pallets, shortStock.Progress)));
				Assert.That((longDemand.Sold, longDemand.Progress), Is.EqualTo((shortDemand.Sold, shortDemand.Progress)));
			}
		}

		[Test]
		public void InvalidRatesAndSavedValuesAreRejected()
		{
			Assert.Throws<ArgumentOutOfRangeException>(() => _ = new TownStock(new Production(0, 5)));
			Assert.Throws<ArgumentOutOfRangeException>(() => _ = new TownStock(Grain, 19));
			Assert.Throws<ArgumentOutOfRangeException>(() => _ = new TownStock(Grain, 18, 1));
			Assert.Throws<ArgumentOutOfRangeException>(() => _ = new TownDemand(new Consumption(4, 5, 61)));
			Assert.Throws<ArgumentOutOfRangeException>(() => _ = new TownDemand(Tools, -1));
			Assert.Throws<ArgumentOutOfRangeException>(() => new TownStock(Grain).Advance(-1));
		}
	}
}
