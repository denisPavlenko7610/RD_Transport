using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RDTransport.Core;

namespace RDTransport.Tests
{
	public sealed class CargoHoldTests
	{
		private const int Imports = 0;
		private const int Tools = 1;
		private const int Seafood = 2;

		[Test]
		public void BoxTruckWithToolsTakesTenImportsAndLeavesEightInTown()
		{
			Dictionary<int, TownStock> stocks = Stocks(18, 0, 0);
			CargoHold hold = new(Region.TruckTypes[Region.BoxTruck].Capacity, false, new[] { new CargoLot(Tools, 4, 2) });
			int cash = 100;
			int fill = hold.Fill(stocks[Imports]);
			Assert.That(fill, Is.EqualTo(10));
			Assert.That(hold.Fit(3, stocks[Imports]), Is.EqualTo(3));

			Assert.That(hold.TryLoad(new[] { new CargoLot(Imports, fill, 1) }, stocks, 80, ref cash), Is.EqualTo(LoadResult.Loaded));
			Assert.That(stocks[Imports].Pallets, Is.EqualTo(8));
			Assert.That(hold.Free, Is.Zero);
			Assert.That(hold.Fill(stocks[Imports]), Is.Zero);
			Assert.That(cash, Is.EqualTo(20));
		}

		private static IEnumerable<TestCaseData> RejectedOrders()
		{
			CargoLot good = new(Tools, 2, 1);
			yield return new TestCaseData(Array.Empty<CargoLot>(), LoadResult.Empty);
			yield return new TestCaseData(new[] { good, new CargoLot(Imports, 0, 1) }, LoadResult.Empty);
			yield return new TestCaseData(new[] { good, new CargoLot(Imports, -1, 1) }, LoadResult.Empty);
			yield return new TestCaseData(new[] { good, new CargoLot(Imports, 1, CargoLot.NoStop) }, LoadResult.WrongStop);
			yield return new TestCaseData(new[] { good, new CargoLot(Seafood, 1, 1, CargoClass.Chilled) }, LoadResult.NeedsCooling);
			yield return new TestCaseData(new[] { good, new CargoLot(9, 1, 1) }, LoadResult.NotEnoughStock);
			yield return new TestCaseData(new[] { good, new CargoLot(Imports, int.MaxValue, 1) }, LoadResult.NotEnoughStock);
			yield return new TestCaseData(new[] { new CargoLot(Tools, 3, 1), new CargoLot(Tools, 3, 2) }, LoadResult.NotEnoughStock);
			yield return new TestCaseData(new[] { good, new CargoLot(Imports, 9, 1) }, LoadResult.NotEnoughSlots);
			yield return new TestCaseData(new[] { good, new CargoLot(Imports, 8, 1) }, LoadResult.NotEnoughCash);
		}

		[TestCaseSource(nameof(RejectedOrders))]
		public void RejectedOrderLeavesStockCashAndCargoUnchanged(CargoLot[] order, LoadResult reason)
		{
			Dictionary<int, TownStock> stocks = Stocks(18, 5, 5);
			CargoLot[] onBoard = { new(Tools, 4, 2) };
			CargoHold hold = new(14, false, onBoard);
			int cash = 79;

			Assert.That(hold.TryLoad(order, stocks, 80, ref cash), Is.EqualTo(reason));
			Assert.That(cash, Is.EqualTo(79));
			Assert.That(stocks.Values.Select(stock => stock.Pallets), Is.EqualTo(new[] { 18, 5, 5 }));
			Assert.That(hold.Lots, Is.EqualTo(onBoard));
		}

		[Test]
		public void MixedLoadFreesSlotsAtEachStop()
		{
			Dictionary<int, TownStock> stocks = Stocks(18, 6, 4);
			CargoHold hold = new(12, true);
			int cash = 100;
			CargoLot[] order = { new(Imports, 3, 1), new(Seafood, 4, 3, CargoClass.Chilled), new(Tools, 2, 1), new(Imports, 2, 3) };
			Assert.That(hold.TryLoad(order, stocks, 100, ref cash), Is.EqualTo(LoadResult.Loaded));
			Assert.That(hold.Free, Is.EqualTo(1));
			Assert.That(hold.FreeAfter(new[] { 1, 2, 3, 1 }), Is.EqualTo(new[] { 6, 6, 12, 12 }));

			Assert.That(hold.Unload(1, lot => lot.Pallets), Is.EqualTo(5));
			Assert.That(hold.Free, Is.EqualTo(6));
			Assert.That(hold.Unload(3, lot => lot.Pallets), Is.EqualTo(6));
			Assert.That(hold.Lots, Is.Empty);
		}

		[Test]
		public void UnsoldGoodsStayOnBoardAndGoToAnotherTown()
		{
			CargoHold hold = new(10, false, new[] { new CargoLot(Imports, 6, 1), new CargoLot(Tools, 2, 1) });
			Assert.That(hold.Unload(1, lot => lot.Good == Imports ? 4 : 0), Is.EqualTo(4));
			Assert.That(hold.Lots, Is.EqualTo(new[] { new CargoLot(Imports, 2, CargoLot.NoStop), new CargoLot(Tools, 2, CargoLot.NoStop) }));

			Assert.That(hold.TrySend(Imports, CargoLot.NoStop, 3, 3), Is.False);
			Assert.That(hold.TrySend(Imports, CargoLot.NoStop, 3, 1), Is.True);
			Assert.That(hold.TrySend(Imports, CargoLot.NoStop, 3, 1), Is.True);
			Assert.That(hold.Lots, Is.EqualTo(new[] { new CargoLot(Tools, 2, CargoLot.NoStop), new CargoLot(Imports, 2, 3) }));
			Assert.That(hold.Unload(3, _ => 99), Is.EqualTo(2));
			Assert.That(hold.Used, Is.EqualTo(2));
		}

		[Test]
		public void PalletsAreConservedThroughRandomTrips()
		{
			Random random = new(11);
			Dictionary<int, TownStock> stocks = Stocks(18, 18, 18);
			CargoHold hold = new(14, true);
			int made = 54;
			int sold = 0;
			int rejected = 0;
			for (int step = 0; step < 3000; step++)
			{
				foreach (TownStock stock in stocks.Values)
					made += stock.Advance(random.Next(0, 9));

				CargoLot[] order = Enumerable.Range(0, random.Next(1, 4))
					.Select(_ => new CargoLot(random.Next(0, 3), random.Next(1, 8), random.Next(0, 3))).ToArray();
				int cash = 1;
				if (hold.TryLoad(order, stocks, 1, ref cash) != LoadResult.Loaded)
					rejected++;

				sold += hold.Unload(random.Next(0, 3), lot => random.Next(0, lot.Pallets + 1));
				foreach (CargoLot lot in hold.Lots.Where(lot => lot.Stop == CargoLot.NoStop).ToArray())
					hold.TrySend(lot.Good, CargoLot.NoStop, random.Next(0, 3), lot.Pallets);

				Assert.That(hold.Free, Is.InRange(0, 14));
				Assert.That(stocks.Values.Sum(stock => stock.Pallets) + hold.Used + sold, Is.EqualTo(made));
			}

			Assert.That(sold, Is.GreaterThan(500));
			Assert.That(rejected, Is.GreaterThan(100));
		}

		[Test]
		public void SavedCargoThatDoesNotFitIsRejected()
		{
			Assert.Throws<ArgumentException>(() => _ = new CargoHold(6, false, new[] { new CargoLot(Tools, 7, 1) }));
			Assert.Throws<ArgumentException>(() => _ = new CargoHold(6, false, new[] { new CargoLot(Seafood, 1, 1, CargoClass.Chilled) }));
			Assert.Throws<ArgumentException>(() => _ = new CargoHold(6, false, new[] { new CargoLot(Tools, 1, -2) }));
		}

		private static Dictionary<int, TownStock> Stocks(int imports, int tools, int seafood)
		{
			Production production = new(18, 5);
			return new Dictionary<int, TownStock>
			{
				[Imports] = new(production, imports),
				[Tools] = new(production, tools),
				[Seafood] = new(production, seafood)
			};
		}
	}
}
