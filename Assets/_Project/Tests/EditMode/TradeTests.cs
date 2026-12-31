using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RDTransport.Application;
using RDTransport.Core;

namespace RDTransport.Tests
{
	public sealed class TradeTests
	{
		private const int Imports = 0;
		private const int Tools = 2;
		private const int Paper = 3;
		private const int Seafood = 5;

		[Test]
		public void LosingCompaniesCanAlwaysRunOnePrepaidDelivery()
		{
			System.Random random = new(39);
			for (int attempt = 0; attempt < 200; attempt++)
			{
				CompanySnapshot company = DispatchSession.NewCompany();
				company.trucks[0].town = random.Next(Region.Towns.Count);
				company.trucks = company.trucks.Append(new TruckSnapshot
				{
					type = random.Next(1, Region.TruckTypes.Count),
					town = random.Next(Region.Towns.Count)
				}).ToArray();
				int fare = company.trucks.Min(truck =>
				{
					TruckType type = Region.TruckTypes[truck.type];
					return Region.Towns.Where(town => town.Id != truck.town)
						.Min(town => Region.FindRoute(truck.town, town.Id, type.Speed, type.RoadCost).Cost + type.TripPremium);
				});
				company.cash = fare;
				Assert.That(new DispatchSession(company).SendPrepaidDelivery(), Is.False);

				int initialCash = random.Next(fare);
				company.cash = initialCash;
				DispatchSession session = new(company);
				(int truck, DispatchQuote quote) = session.PrepaidDelivery();
				Assert.That(quote, Is.Not.Null);
				Assert.That(quote.Cost, Is.Zero);
				Assert.That(session.SendPrepaidDelivery(), Is.True);
				Assert.That(session.Cash, Is.EqualTo(initialCash));
				Assert.That(session.Truck(truck).Driving, Is.True);
				Assert.That(session.SendPrepaidDelivery(), Is.False);
				while (session.Tick < quote.Arrival)
					session.Advance();

				Assert.That(session.Cash, Is.EqualTo(initialCash + DispatchSession.PrepaidDeliveryPayout));
				Assert.That(session.SendPrepaidDelivery(), Is.False);
				session.Advance();
				Assert.That(session.Cash, Is.EqualTo(initialCash + DispatchSession.PrepaidDeliveryPayout));
			}
		}

		[Test]
		public void TradeTripTakesStockChargesTheRoadAndSellsAtThePreviewedPrice()
		{
			DispatchSession session = new(DispatchSession.NewCompany());
			TradePlan plan = session.PlanTrade(0, 1, Load((Imports, 6)));
			Assert.That(plan.Block, Is.Null);
			Assert.That((plan.Loading, plan.Free, plan.Selling, plan.Staying), Is.EqualTo((6, 0, 6, 0)));
			Assert.That(plan.Quote.Cost, Is.EqualTo(80));
			Assert.That(plan.Quote.Payout, Is.EqualTo(6 * 20));

			Assert.That(session.SendTrade(0, 1, Load((Imports, 6))), Is.True);
			Assert.That(session.Cash, Is.EqualTo(620));
			Assert.That(session.StockLeft(0, Imports), Is.EqualTo(12));
			Assert.That(session.ExpectedSale(0), Is.EqualTo(120));
			AdvanceTo(session, 12);
			Assert.That(session.Cash, Is.EqualTo(740));
			Assert.That(session.Truck(0).cargo, Is.Empty);
			Assert.That(session.TryTakeSale(out TradeSale sale), Is.True);
			Assert.That(sale, Is.EqualTo(new TradeSale(0, 1, 6, 120)));
			Assert.That(session.TryTakeSale(out _), Is.False);
			AssertRestores(session);
		}

		[TestCase(1, 1)]
		[TestCase(14, 5)]
		[TestCase(22, 5)]
		[TestCase(26, 5)]
		public void PriceStepsMatchTheQuoteAndTheSettlement(int amount, int destination)
		{
			CompanySnapshot company = DispatchSession.NewCompany();
			company.trucks = new[] { new TruckSnapshot(), new TruckSnapshot { type = 4 } };
			company.stocks[0].pallets = 40;
			DispatchSession session = new(company);
			Assert.That(session.SendTrade(0, destination, Load((Imports, 3))), Is.True);
			while (session.Truck(0).Driving)
				session.Advance();
			Assert.That(session.TryTakeSale(out _), Is.True);

			List<int> prices = session.PriceSteps(1, destination, Imports).SelectMany(step => Enumerable.Repeat(step.Price, step.Pallets)).ToList();
			Assert.That(prices.Count, Is.EqualTo(UpgradeRules.TruckCapacity(session.Truck(1))));
			Assert.That(prices, Is.Ordered.Descending);
			for (int pallets = 0; pallets <= amount; pallets++)
				Assert.That(session.PlanTrade(1, destination, Load((Imports, pallets))).Quote.Payout, Is.EqualTo(prices.Take(pallets).Sum()));

			Assert.That(session.SendTrade(1, destination, Load((Imports, amount))), Is.True);
			Assert.That(session.PriceSteps(1, 0, Imports).SelectMany(step => Enumerable.Repeat(step.Price, step.Pallets)), Is.EqualTo(prices));
			while (session.Truck(1).Driving)
				session.Advance();

			Assert.That(session.TryTakeSale(out TradeSale sale), Is.True);
			Assert.That(sale.Income, Is.EqualTo(prices.Take(amount).Sum()));
		}

		[Test]
		public void PriceStepsAreEmptyWhereTheGoodIsNotBought()
		{
			DispatchSession session = new(DispatchSession.NewCompany());
			Assert.That(session.PriceSteps(0, 2, Tools), Is.Empty);
			Assert.That(session.PriceSteps(0, 0, Imports), Is.Empty);
		}

		[Test]
		public void ForecastCountsVehiclesThatArriveEarlierAndMatchesTheSale()
		{
			CompanySnapshot company = DispatchSession.NewCompany();
			company.trucks = new[] { new TruckSnapshot(), new TruckSnapshot { type = Region.BoxTruck }, new TruckSnapshot { type = 5 } };
			DispatchSession session = new(company);
			Assert.That(session.SendTrade(1, 5, Load((Imports, 8))), Is.True);
			Assert.That(session.SendTrade(2, 5, Load((Imports, 4))), Is.True);
			int expected = session.PlanTrade(0, 5, Load((Imports, 6))).Quote.Payout;
			Assert.That(expected, Is.LessThan(6 * 27));
			Assert.That(session.SendTrade(0, 5, Load((Imports, 6))), Is.True);

			int[] forecasts = { session.ExpectedSale(0), session.ExpectedSale(1), session.ExpectedSale(2) };
			Assert.That(forecasts[0], Is.EqualTo(expected));
			AdvanceTo(session, 40);
			int[] sales = new int[3];
			while (session.TryTakeSale(out TradeSale sale))
				sales[sale.Truck] = sale.Income;

			Assert.That(sales, Is.EqualTo(forecasts));
		}

		[Test]
		public void SeveralStopsFreeTheirSlotsPayOnceAndSellAsPlanned()
		{
			CompanySnapshot company = DispatchSession.NewCompany();
			company.trucks = new[] { new TruckSnapshot(), new TruckSnapshot { type = Region.Reefer } };
			DispatchSession session = new(company);
			TradeStop[] stops = { new(2, Load((Imports, 4))), new(4, Load((Imports, 3), (Seafood, 2))), new(5, Load((Imports, 1))) };
			TradePlan plan = session.PlanTrip(1, stops);
			Assert.That(plan.Block, Is.Null);
			Assert.That((plan.Loading, plan.Free, plan.Selling, plan.Staying), Is.EqualTo((10, 2, 10, 0)));
			Assert.That(plan.Stops.Select(stop => stop.Town), Is.EqualTo(new[] { 2, 4, 5 }));
			Assert.That(plan.Stops.Select(stop => stop.Free), Is.EqualTo(new[] { 6, 11, 12 }));
			Assert.That(plan.Stops.Sum(stop => stop.Income), Is.EqualTo(plan.Quote.Payout));
			Assert.That(plan.Quote.Cost, Is.EqualTo(65 + 85 + 55 + Region.TruckTypes[Region.Reefer].TripPremium));
			Assert.That(plan.Quote.Delivery.Stops, Is.EqualTo(new[] { 0, 2, 4, 5 }));

			int cash = session.Cash;
			Assert.That(session.SendTrip(1, stops), Is.True);
			Assert.That(session.Cash, Is.EqualTo(cash - plan.Quote.Cost));
			Assert.That(session.StockLeft(0, Imports), Is.EqualTo(10));
			Assert.That(session.ExpectedSale(1), Is.EqualTo(plan.Quote.Payout));

			List<TradeSale> sales = new();
			foreach (StopPlan stop in plan.Stops)
			{
				session = AssertRestores(session);
				AdvanceTo(session, (int)stop.Arrival);
				while (session.TryTakeSale(out TradeSale sale))
					sales.Add(sale);

				Assert.That(session.PalletsAboard(1), Is.EqualTo(12 - stop.Free));
			}

			Assert.That(sales, Is.EqualTo(plan.Stops.Select(stop => new TradeSale(1, stop.Town, stop.Selling, stop.Income))));
			Assert.That(session.Cash, Is.EqualTo(cash - plan.Quote.Cost + plan.Quote.Payout));
			Assert.That(session.Truck(1).Driving, Is.False);
			Assert.That(session.Truck(1).town, Is.EqualTo(5));
			AssertRestores(session);
		}

		[Test]
		public void RejectedTripWithSeveralStopsChangesNothing()
		{
			CompanySnapshot company = DispatchSession.NewCompany();
			company.cash = 150;
			DispatchSession session = new(company);
			string before = UnityEngine.JsonUtility.ToJson(session.Capture());
			TradeStop first = new(2, Load((Imports, 4)));
			(string Reason, TradeStop[] Stops)[] rejected =
			{
				("none", new TradeStop[0]),
				("own town", new[] { first, new TradeStop(0, Load()) }),
				("twice", new[] { first, new TradeStop(2, Load()) }),
				("unknown town", new[] { first, new TradeStop(6, Load()) }),
				("slots", new[] { first, new TradeStop(1, Load((Imports, 3))) }),
				("stock", new[] { first, new TradeStop(1, Load((Tools, 1))) }),
				("cooling", new[] { first, new TradeStop(1, Load((Seafood, 1))) }),
				("negative", new[] { first, new TradeStop(1, Load((Imports, -1))) }),
				("cash", new[] { first, new TradeStop(1, Load()), new TradeStop(3, Load()) })
			};
			foreach ((string reason, TradeStop[] stops) in rejected)
			{
				Assert.That(session.SendTrip(0, stops), Is.False, reason);
				Assert.That(session.PlanTrip(0, stops).Block, Is.Not.Null, reason);
				Assert.That(UnityEngine.JsonUtility.ToJson(session.Capture()), Is.EqualTo(before), reason);
			}

			CompanySnapshot stocked = DispatchSession.NewCompany();
			stocked.trucks = new[] { new TruckSnapshot(), new TruckSnapshot { type = Region.SemiTrailer } };
			DispatchSession semi = new(stocked);
			Assert.That(semi.SendTrip(1, new[] { new TradeStop(2, Load((Imports, 10))), new TradeStop(1, Load((Imports, 9))) }), Is.False,
				"Two stops share the stock of 18.");
		}

		[Test]
		public void LaterStopsCountInTheForecastOfOtherVehicles()
		{
			CompanySnapshot company = DispatchSession.NewCompany();
			company.cash = 700;
			company.trucks = new[] { new TruckSnapshot(), new TruckSnapshot { type = Region.BoxTruck } };
			DispatchSession session = new(company);
			Assert.That(session.SendTrip(0, new[] { new TradeStop(2, Load()), new TradeStop(5, Load((Imports, 6))) }), Is.True);
			AdvanceTo(session, 4);
			TradePlan plan = session.PlanTrade(1, 5, Load((Imports, 6)));
			Assert.That(plan.Stops[0].Arrival, Is.GreaterThan(23));
			Assert.That(plan.Quote.Payout, Is.LessThan(5 * 27 + 24));
			Assert.That(session.SendTrade(1, 5, Load((Imports, 6))), Is.True);
			AdvanceTo(session, (int)plan.Stops[0].Arrival);
			TradeSale last = null;
			while (session.TryTakeSale(out TradeSale sale))
				last = sale;

			Assert.That(last, Is.EqualTo(new TradeSale(1, 5, 6, plan.Quote.Payout)));
		}

		[Test]
		public void SaveRejectsImpossibleNextStops()
		{
			DispatchSession session = new(DispatchSession.NewCompany());
			Assert.That(session.SendTrip(0, new[] { new TradeStop(2, Load((Imports, 2))), new TradeStop(5, Load((Imports, 2))) }), Is.True);
			Assert.That(CompanySaveRules.IsValid(session.Capture()), Is.True);
			foreach (int[] next in new[] { null, new[] { 2 }, new[] { 0 }, new[] { 6 }, new[] { 5, 5 }, new[] { 3 } })
			{
				CompanySnapshot save = session.Capture();
				save.trucks[0].nextStops = next;
				Assert.That(CompanySaveRules.IsValid(save), Is.False);
			}

			CompanySnapshot parked = DispatchSession.NewCompany();
			parked.trucks[0].nextStops = new[] { 1 };
			Assert.That(CompanySaveRules.IsValid(parked), Is.False);
		}

		[Test]
		public void RejectedTradeChangesNothing()
		{
			CompanySnapshot company = DispatchSession.NewCompany();
			company.cash = 79;
			DispatchSession session = new(company);
			Assert.That(session.SendTrade(0, 1, Load((Imports, 1))), Is.False, "cash");
			Assert.That(session.SendTrade(0, 0, Load((Imports, 1))), Is.False, "own town");
			Assert.That(session.SendTrade(0, 2, Load((Imports, 7))), Is.False, "slots");
			Assert.That(session.SendTrade(0, 2, Load((Tools, 1))), Is.False, "stock");
			Assert.That(session.SendTrade(0, 2, Load((Seafood, 1))), Is.False, "cooling");
			Assert.That(session.SendTrade(0, 2, Load((Imports, -1))), Is.False, "negative");
			Assert.That(session.Cash, Is.EqualTo(79));
			Assert.That(session.StockLeft(0, Imports), Is.EqualTo(18));
			Assert.That(session.Truck(0).Driving, Is.False);
		}

		[Test]
		public void UnsoldGoodsStayOnBoardTakeSlotsSurviveAReloadAndSellInTheNextTown()
		{
			CompanySnapshot company = DispatchSession.NewCompany();
			company.trucks[0].town = 2;
			DispatchSession session = new(company);
			Assert.That(session.Accept(3), Is.True);
			TradePlan plan = session.PlanTrade(0, 4, Load((Tools, 4)));
			Assert.That((plan.Selling, plan.Staying, plan.Quote.Payout), Is.EqualTo((0, 4, 0)));
			Assert.That(session.SendTrade(0, 4, Load((Tools, 4))), Is.True);
			AdvanceTo(session, 13);
			Assert.That(session.Truck(0).town, Is.EqualTo(4));
			Assert.That(session.PalletsAboard(0), Is.EqualTo(4));
			Assert.That(session.DispatchBlock(3, 0, session.Quote(3, 0)), Does.Contain("on board"));

			session = AssertRestores(session);
			Assert.That(session.PlanTrade(0, 5, Load()).Selling, Is.EqualTo(4));
			Assert.That(session.SendTrade(0, 5, Load((Tools, 2))), Is.True);
			session = AssertRestores(session);
			int cash = session.Cash;
			AdvanceTo(session, 22);
			Assert.That(session.Cash, Is.EqualTo(cash + 6 * 28));
			Assert.That(session.PalletsAboard(0), Is.Zero);
		}

		[Test]
		public void EveryTownSellsAGoodToEveryOtherTown()
		{
			foreach (Town from in Region.Towns)
			{
				foreach (Town to in Region.Towns.Where(town => town.Id != from.Id))
				{
					bool sells = TradeCatalog.Supplies.Any(supply => supply.Town == from.Id && TradeCatalog.FindDemand(to.Id, supply.Good) != null);
					Assert.That(sells, Is.True, $"{from.Name} to {to.Name}");
				}
			}

			Assert.That(TradeCatalog.Supplies.Any(supply => TradeCatalog.FindDemand(supply.Town, supply.Good) != null), Is.False);
			for (int good = 0; good < TradeCatalog.Goods.Count; good++)
				Assert.That(TradeCatalog.Goods[good].Id, Is.EqualTo(good));
		}

		[Test]
		public void DamagedTradeDataIsRejected()
		{
			Assert.That(IsValid(_ => { }), Is.True);
			Assert.That(IsValid(save => save.stocks[0].pallets = 41), Is.False);
			Assert.That(IsValid(save => save.stocks[1].good = Paper), Is.False);
			Assert.That(IsValid(save => save.demands[0].sold = -1), Is.False);
			Assert.That(IsValid(save => save.demands = null), Is.False);
			Assert.That(IsValid(save => save.tradeIncome = -1), Is.False);
			Assert.That(IsValid(save => save.cash = 5000), Is.False);
			Assert.That(IsValid(save => save.trucks[0].cargo = null), Is.False);
			Assert.That(IsValid(save => save.trucks[0].cargo = Lot(Tools, 3, -1)), Is.True);
			Assert.That(IsValid(save => save.trucks[0].cargo = Lot(Tools, 7, -1)), Is.False);
			Assert.That(IsValid(save => save.trucks[0].cargo = Lot(Tools, 3, 1)), Is.False);
			Assert.That(IsValid(save => save.trucks[0].cargo = Lot(Seafood, 3, -1)), Is.False);
			Assert.That(IsValid(save => save.trucks[0].cargo = Lot(8, 3, -1)), Is.False);
		}

		[Test]
		public void SaveWithAnOlderCatalogKeepsItsKnownGoodsWithinTheNewCaps()
		{
			CompanySnapshot save = DispatchSession.NewCompany();
			save.stocks = new[]
			{
				new StockSnapshot { town = 0, good = Imports, pallets = 99, progress = 3 },
				new StockSnapshot { town = 4, good = Tools, pallets = 7, progress = 1 },
				new StockSnapshot { town = 0, good = 9, pallets = 5 }
			};
			save.demands = new[] { new DemandSnapshot { town = 1, good = Imports, sold = 4, progress = 90 } };
			CompanySaveRules.MatchTradeCatalog(save);

			DispatchSession session = new(save);
			Assert.That(session.StockLeft(0, Imports), Is.EqualTo(40));
			Assert.That(session.StockLeft(4, Tools), Is.EqualTo(7));
			Assert.That(session.StockLeft(1, 1), Is.EqualTo(DispatchSession.NewCompany().stocks.First(stock => stock.town == 1).pallets));
			Assert.That(save.demands.First(entry => entry.town == 1 && entry.good == Imports).sold, Is.EqualTo(4));
		}

		private static bool IsValid(System.Action<CompanySnapshot> damage)
		{
			CompanySnapshot save = DispatchSession.NewCompany();
			damage(save);
			return CompanySaveRules.IsValid(save);
		}

		private static CargoSnapshot[] Lot(int good, int pallets, int stop) =>
			new[] { new CargoSnapshot { good = good, pallets = pallets, stop = stop } };

		private static DispatchSession AssertRestores(DispatchSession session)
		{
			CompanySnapshot saved = session.Capture();
			DispatchSession restored = new(saved);
			Assert.That(restored.Cash, Is.EqualTo(session.Cash));
			Assert.That(restored.Capture().stocks, Is.EqualTo(saved.stocks));
			Assert.That(restored.Capture().demands, Is.EqualTo(saved.demands));
			Assert.That(restored.Truck(0).cargo, Is.EqualTo(saved.trucks[0].cargo));
			return restored;
		}

		private static Dictionary<int, int> Load(params (int Good, int Pallets)[] goods) =>
			goods.ToDictionary(item => item.Good, item => item.Pallets);

		private static void AdvanceTo(DispatchSession session, int tick)
		{
			while (session.Tick < tick)
				session.Advance();
		}
	}
}
