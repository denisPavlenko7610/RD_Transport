using System.Linq;
using NUnit.Framework;
using RDTransport.Application;
using RDTransport.Core;

namespace RDTransport.Tests
{
	public sealed class TruckTypeTests
	{
		[Test]
		public void EveryModelHasItsOwnFiguresAndNoneIsWorseInEveryWay()
		{
			foreach (TruckType model in Region.TruckTypes)
			{
				foreach (TruckType other in Region.TruckTypes.Where(type => type != model))
				{
					bool beaten = other.Capacity >= model.Capacity && other.Speed >= model.Speed && other.RoadCost <= model.RoadCost &&
					              other.Price <= model.Price && other.TripPremium <= model.TripPremium && (other.Refrigerated || !model.Refrigerated);
					Assert.That(beaten, Is.False, $"{other.Name} beats {model.Name} in every figure.");
				}
			}
		}

		[Test]
		public void SpeedAndRoadCostOfTheModelShapeTheQuote()
		{
			DispatchSession session = Fleet(0, 5, 3);
			session.Accept(0);
			DispatchQuote van = session.Quote(0, 0);
			DispatchQuote express = session.Quote(0, 1);
			DispatchQuote electric = session.Quote(0, 2);

			Assert.That(express.Arrival, Is.LessThan(van.Arrival));
			Assert.That(express.Cost * Region.TruckTypes[0].Capacity, Is.GreaterThan(van.Cost * Region.TruckTypes[5].Capacity), "cost per slot");
			Assert.That(electric.Cost, Is.EqualTo(van.Cost / 2));
		}

		[TestCase(1)]
		[TestCase(2)]
		[TestCase(3)]
		[TestCase(4)]
		[TestCase(5)]
		[TestCase(6)]
		[TestCase(7)]
		public void EveryModelIsBoughtLoadedDrivenAndRestored(int type)
		{
			DispatchSession session = Rich(0);
			int cash = session.Cash;
			Assert.That(session.BuyTruck(type), Is.True);
			Assert.That(session.Cash, Is.EqualTo(cash - Region.TruckTypes[type].Price));

			session.Accept(0);
			Assert.That(session.Dispatch(0, 1), Is.True);
			long arrival = session.ActiveTrip(session.Truck(1)).Arrival;
			session.Advance();

			DispatchSession restored = new(session.Capture());
			Assert.That(restored.Truck(1).type, Is.EqualTo(type));
			Assert.That(restored.ActiveTrip(restored.Truck(1)).Arrival, Is.EqualTo(arrival));
			while (restored.Tick < arrival)
				restored.Advance();

			Assert.That(restored.Status(0), Is.EqualTo(OrderStatus.Delivered));
			Assert.That(restored.Truck(1).Driving, Is.False);
			Assert.That(CompanySaveRules.IsValid(restored.Capture()), Is.True);
		}

		[Test]
		public void SeveralTrucksOfOneModelCanBeOwnedUpToTheFleetLimit()
		{
			DispatchSession session = Fleet(Enumerable.Repeat(0, DispatchSession.MaxFleet - 1).ToArray());
			Assert.That(session.BuyTruck(5), Is.True);
			Assert.That(session.CountTrucks(5), Is.EqualTo(1));
			Assert.That(session.CanBuyTruck(5), Is.False);
			Assert.That(CompanySaveRules.IsValid(session.Capture()), Is.True);
		}

		[Test]
		public void TripFromAnOlderSaveKeepsItsArrival()
		{
			DispatchSession session = Fleet(0, Region.BoxTruck);
			session.Accept(0);
			Assert.That(session.Dispatch(0, 1), Is.True);
			Assert.That(session.ActiveTrip(session.Truck(1)).Arrival, Is.EqualTo(14));

			CompanySnapshot old = session.Capture();
			old.trucks[1].tripSpeed = 0;
			DispatchSession restored = new(old);
			Assert.That(restored.ActiveTrip(restored.Truck(1)).Arrival, Is.EqualTo(12));
		}

		private static DispatchSession Fleet(params int[] types) => new(Company(types));

		/// <summary>A company that has already delivered every contract except the first one.</summary>
		private static DispatchSession Rich(params int[] types)
		{
			CompanySnapshot company = Company(types);
			for (int order = 1; order < Region.Contracts.Count; order++)
			{
				company.orders[order] = OrderStatus.Delivered;
				company.payouts[order] = Region.Contracts[order].Payout;
				company.cash += company.payouts[order];
			}

			return new DispatchSession(company);
		}

		private static CompanySnapshot Company(int[] types)
		{
			CompanySnapshot company = DispatchSession.NewCompany();
			company.trucks = types.Select(type => new TruckSnapshot { type = type }).ToArray();
			return company;
		}
	}
}
