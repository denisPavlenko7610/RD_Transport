using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using NUnit.Framework;
using RDTransport.Application;
using RDTransport.Core;

namespace RDTransport.Tests
{
	/// <summary>Drives every truck back and forth on every route for 16 game hours and compares the profit.</summary>
	public sealed class BalanceTests
	{
		private const int Minutes = 960;

		private static readonly (int From, int To)[] Routes = Enumerable.Range(0, Region.Towns.Count)
			.SelectMany(from => Enumerable.Range(from + 1, Region.Towns.Count - from - 1).Select(to => (from, to))).ToArray();

		private double[,] _profit;

		[OneTimeSetUp]
		public void DriveEveryRoute()
		{
			_profit = new double[Region.TruckTypes.Count, Routes.Length];
			for (int type = 0; type < Region.TruckTypes.Count; type++)
			{
				for (int route = 0; route < Routes.Length; route++)
					_profit[type, route] = ProfitPerMinute(type, Routes[route].From, Routes[route].To);
			}

			TestContext.WriteLine(Report());
		}

		[Test]
		public void StarterVanEarnsOnEveryRoute()
		{
			for (int route = 0; route < Routes.Length; route++)
				Assert.That(_profit[0, route], Is.GreaterThan(1), Name(route));
		}

		[Test]
		public void EveryTruckEarnsOnAlmostEveryRoute()
		{
			for (int type = 0; type < Region.TruckTypes.Count; type++)
				Assert.That(RoutesOf(type).Count(profit => profit <= 0), Is.LessThanOrEqualTo(1), Region.TruckTypes[type].Name);
		}

		[Test]
		public void EveryTruckBeatsAllCheaperOnesOnSomeRoute()
		{
			for (int type = 1; type < Region.TruckTypes.Count; type++)
			{
				int[] cheaper = Enumerable.Range(0, Region.TruckTypes.Count)
					.Where(other => Region.TruckTypes[other].Price < Region.TruckTypes[type].Price).ToArray();
				double lead = Enumerable.Range(0, Routes.Length).Max(route => _profit[type, route] / cheaper.Max(other => _profit[other, route]));
				Assert.That(lead, Is.GreaterThan(1.05), Region.TruckTypes[type].Name);
			}
		}

		[Test]
		public void NoRouteAndNoTruckWinsEverywhere()
		{
			int[] bestRoutes = Enumerable.Range(0, Region.TruckTypes.Count).Select(BestRoute).ToArray();
			Assert.That(bestRoutes.Distinct().Count(), Is.GreaterThanOrEqualTo(4));
			Assert.That(bestRoutes.GroupBy(route => route).Max(group => group.Count()), Is.LessThanOrEqualTo(Region.TruckTypes.Count / 2));

			int[] bestTrucks = Enumerable.Range(0, Routes.Length)
				.Select(route => Enumerable.Range(0, Region.TruckTypes.Count).OrderByDescending(type => _profit[type, route]).First()).ToArray();
			Assert.That(bestTrucks.Distinct().Count(), Is.GreaterThanOrEqualTo(4));
		}

		private static double ProfitPerMinute(int type, int from, int to)
		{
			CompanySnapshot company = DispatchSession.NewCompany();
			company.tradeIncome = 100_000;
			company.cash = 100_000;
			company.trucks = new[] { new TruckSnapshot { town = from }, new TruckSnapshot { type = type, town = from } };
			DispatchSession session = new(company);
			int destination = to;
			while (session.Tick < Minutes)
			{
				if (!session.SendTrade(1, destination, BestLoad(session, destination)))
					Assert.Fail($"{Region.TruckTypes[type].Name} could not leave.");

				while (session.Truck(1).Driving)
					session.Advance();

				destination = destination == to ? from : to;
			}

			return (session.Cash - company.cash) / (double)session.Tick;
		}

		/// <summary>Adds the best-paid pallet until the truck is full or the town is empty.</summary>
		private static Dictionary<int, int> BestLoad(DispatchSession session, int destination)
		{
			TruckSnapshot truck = session.Truck(1);
			TruckType model = Region.TruckTypes[truck.type];
			List<int> pallets = new();
			foreach (Good good in TradeCatalog.Goods.Where(good => model.Supports(good.CargoClass) && TradeCatalog.FindDemand(destination, good.Id) != null))
			{
				int income = 0;
				int most = Math.Min(model.Capacity, session.StockLeft(truck.town, good.Id));
				for (int amount = 1; amount <= most; amount++)
				{
					int total = session.PlanTrade(1, destination, new Dictionary<int, int> { [good.Id] = amount }).Quote.Payout;
					pallets.Add((total - income) * TradeCatalog.Goods.Count + good.Id);
					income = total;
				}
			}

			return pallets.OrderByDescending(value => value).Take(model.Capacity)
				.GroupBy(value => value % TradeCatalog.Goods.Count).ToDictionary(group => group.Key, group => group.Count());
		}

		private string Report()
		{
			StringBuilder text = new("Profit per minute (per slot and 100 minutes)\n");
			text.AppendLine(string.Join(" | ", Region.TruckTypes.Select(type => type.Name).Prepend("Route")));
			for (int route = 0; route < Routes.Length; route++)
			{
				text.AppendLine(string.Join(" | ", Enumerable.Range(0, Region.TruckTypes.Count)
					.Select(type => $"{_profit[type, route]:0.0} ({_profit[type, route] * 100 / Region.TruckTypes[type].Capacity:0})").Prepend(Name(route))));
			}

			return text.ToString();
		}

		private IEnumerable<double> RoutesOf(int type) => Enumerable.Range(0, Routes.Length).Select(route => _profit[type, route]);

		private int BestRoute(int type) => Enumerable.Range(0, Routes.Length).OrderByDescending(route => _profit[type, route]).First();

		private static string Name(int route) => $"{Region.Towns[Routes[route].From].Name} - {Region.Towns[Routes[route].To].Name}";
	}
}
