using System.Linq;
using NUnit.Framework;
using RDTransport.Application;
using RDTransport.Core;

namespace RDTransport.Tests
{
	public sealed class RenewableContractTests
	{
		[Test]
		public void BoardStaysFullForOneHundredDaysAndMatchesCatchUpAndReload()
		{
			const int minutesPerDay = 1440;
			DispatchSession live = new(DispatchSession.NewCompany(42));
			DispatchSession catchUp = new(DispatchSession.NewCompany(42));
			Assert.That(Offers(live), Is.Not.EqualTo(Offers(new DispatchSession(DispatchSession.NewCompany(43)))));
			int[] counts = new int[Region.Towns.Count];

			for (int day = 0; day < 100; day++)
			{
				for (int minute = 0; minute < minutesPerDay; minute++)
				{
					foreach (Contract contract in live.Contracts)
					{
						if (contract.Id >= Region.Contracts.Count && live.Status(contract.Id) == OrderStatus.Offered &&
						    !live.Expired(contract.Id))
							counts[contract.Origin]++;
					}

					if (counts.Any(count => count != 1))
						Assert.Fail($"Expected one live offer per town at tick {live.Tick}.");

					System.Array.Clear(counts, 0, counts.Length);
					live.Advance();
				}

				catchUp = new DispatchSession(catchUp.Capture());
				for (int minute = 0; minute < minutesPerDay; minute++)
					catchUp.Advance();

				Assert.That(Offers(catchUp), Is.EqualTo(Offers(live)));
				Assert.That(Offers(new DispatchSession(live.Capture())), Is.EqualTo(Offers(live)));
			}

			Assert.That(live.Contracts.Count, Is.EqualTo(Region.Contracts.Count + Region.Towns.Count));
		}

		[Test]
		public void AcceptanceReplenishesBoardAndDeliverySurvivesReload()
		{
			DispatchSession session = new(DispatchSession.NewCompany(42));
			int order = Region.Contracts.Count;
			Contract terms = session.Contracts[order];
			int good = session.RenewableGood(order);
			Demand buyer = TradeCatalog.FindDemand(terms.Destination, good);
			Assert.That(buyer, Is.Not.Null);
			Assert.That(terms.Payout - buyer.Price, Is.InRange(40, 60));
			Assert.That(session.Makes(terms.Origin, good), Is.True);
			Assert.That(session.Accept(order), Is.True);
			Assert.That(Offers(session).Count(offer => offer.Contract.Origin == terms.Origin), Is.EqualTo(1));

			while (session.Tick < 1440)
				session.Advance();

			Assert.That(session.Contracts[order], Is.EqualTo(terms));
			Assert.That(session.Dispatch(order, 0), Is.True);
			session = new DispatchSession(session.Capture());
			while (session.Truck(0).Driving)
				session.Advance();

			Assert.That(session.Payout(order), Is.EqualTo(terms.Payout / 2));
			int cash = session.Cash;
			session = new DispatchSession(session.Capture());
			session.Advance();
			Assert.That(session.Cash, Is.EqualTo(cash));
		}

		private static (Contract Contract, long Deadline, int Good)[] Offers(DispatchSession session) =>
			session.Contracts.Where(contract => contract.Id >= Region.Contracts.Count &&
				session.Status(contract.Id) == OrderStatus.Offered && !session.Expired(contract.Id))
				.Select(contract => (contract, session.Deadline(contract.Id), session.RenewableGood(contract.Id))).ToArray();
	}
}
