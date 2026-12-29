using NUnit.Framework;
using RDTransport.Application;
using RDTransport.Core;

namespace RDTransport.Tests
{
	public sealed class NetworkDispatchTests
	{
		[Test]
		public void CargoAtSecondDepotWaitsForHandlingAndSettlesOnlyAtDestination()
		{
			DispatchSession session = new(DispatchSession.NewCompany());
			Assert.That(session.OpenRidge(), Is.False);
			Assert.That(session.Accept(0) && session.Dispatch(0, 0), Is.True);
			AdvanceTo(session, 12);

			Assert.That(session.OpenRidge(), Is.True);
			Assert.That(session.Accept(1) && session.SetTransfer(1, DispatchSession.Ridge), Is.True);
			Assert.That(session.StartLine(0, DispatchSession.Ridge, 15, false), Is.True);
			AdvanceTo(session, 13);
			Assert.That(session.DepotStock(DispatchSession.Ridge), Is.EqualTo((0, 3)));
			Assert.That(session.Payout(1), Is.Zero);

			AdvanceTo(session, 22);
			Assert.That(session.DepotStock(DispatchSession.Ridge), Is.EqualTo((3, 0)));
			Assert.That(session.Status(1), Is.EqualTo(OrderStatus.AtDepot));
			Assert.That(session.ReadyAt(1), Is.EqualTo(25));
			Assert.That(session.StopLine(0), Is.True);
			Assert.That(session.Dispatch(1, 0), Is.False);
			Assert.That(session.Payout(1), Is.Zero);

			DispatchSession loaded = new(session.Capture());
			AdvanceTo(loaded, 25);
			Assert.That(loaded.Dispatch(1, 0), Is.True);
			Assert.That(loaded.DepotStock(DispatchSession.Ridge), Is.EqualTo((0, 0)));
			AdvanceTo(loaded, 36);
			Assert.That(loaded.Status(1), Is.EqualTo(OrderStatus.Delivered));
			Assert.That(loaded.Payout(1), Is.EqualTo(180));
			Assert.That(loaded.Cash, Is.EqualTo(720));
		}

		[Test]
		public void AnIncomingLoadReservesSpaceBeforeTheTruckArrives()
		{
			CompanySnapshot save = DispatchSession.NewCompany();
			save.trucks = new[] { new TruckSnapshot(), new TruckSnapshot { type = 1 } };
			save.ridgeDepot = true;
			DispatchSession session = new(save);
			Assert.That(session.Accept(9) && session.SetTransfer(9, DispatchSession.Ridge), Is.True);
			Assert.That(session.Accept(0) && session.SetTransfer(0, DispatchSession.Ridge), Is.True);
			Assert.That(session.Dispatch(9, 1), Is.True);

			int cash = session.Cash;
			Assert.That(session.DepotStock(DispatchSession.Ridge), Is.EqualTo((0, 11)));
			Assert.That(session.Dispatch(0, 0), Is.False);
			Assert.That(session.Cash, Is.EqualTo(cash));
			Assert.That(session.Status(0), Is.EqualTo(OrderStatus.Accepted));
			Assert.That(CompanySaveRules.IsValid(session.Capture()), Is.True);
		}

		[Test]
		public void LineUnloadsBeforeSameTickBackhaulAndHoldsWithoutFreight()
		{
			DispatchSession session = new(DispatchSession.NewCompany());
			Assert.That(session.Accept(0) && session.Accept(1), Is.True);
			Assert.That(session.StartLine(0, 1, 12, false), Is.True);
			Assert.That(session.Dispatch(0, 0), Is.False);
			AdvanceTo(session, 13);

			Assert.That(session.Status(0), Is.EqualTo(OrderStatus.Delivered));
			Assert.That(session.Status(1), Is.EqualTo(OrderStatus.InTransit));
			Assert.That(session.Truck(0).order, Is.EqualTo(1));
			Assert.That(session.Truck(0).departure, Is.EqualTo(13));
			Assert.That(session.Truck(0).Line.nextDeparture, Is.EqualTo(25));

			AdvanceTo(session, 25);
			Assert.That(session.Payout(1), Is.EqualTo(180));
			Assert.That(session.Truck(0).Line.status, Is.EqualTo(LineStatus.NoFreight));
			Assert.That(session.Truck(0).Driving, Is.False);
			Assert.That(session.Cash, Is.EqualTo(1020));
		}

		[Test]
		public void EmptyDepartureHasNoCargoButStillCostsMoneyAndRestores()
		{
			DispatchSession session = new(DispatchSession.NewCompany());
			Assert.That(session.StartLine(0, 1, 20, true), Is.True);
			session.Advance();

			DispatchSession restored = new(session.Capture());
			Assert.That(restored.Truck(0).Driving, Is.True);
			Assert.That(restored.Truck(0).Cargo(), Is.Empty);
			Assert.That(restored.Cash, Is.EqualTo(620));
			AdvanceTo(restored, 13);
			Assert.That(restored.Truck(0).town, Is.EqualTo(1));
			Assert.That(restored.Cash, Is.EqualTo(620));
		}

		[Test]
		public void LineLoadsEarlierDeadlinesFirstAndReservesCombinedTransferVolume()
		{
			CompanySnapshot save = DispatchSession.NewCompany();
			save.trucks = new[] { new TruckSnapshot(), new TruckSnapshot { type = 1 } };
			save.ridgeDepot = true;
			DispatchSession session = new(save);
			Assert.That(session.Accept(9) && session.SetTransfer(9, DispatchSession.Ridge), Is.True);
			Assert.That(session.Accept(2), Is.True);
			Assert.That(session.Accept(0) && session.SetTransfer(0, DispatchSession.Ridge), Is.True);
			Assert.That(session.StartLine(1, DispatchSession.Ridge, 15, false), Is.True);

			session.Advance();
			Assert.That(session.Truck(1).Cargo(), Is.EqualTo(new[] { 0, 2 }));
			Assert.That(session.DepotStock(DispatchSession.Ridge), Is.EqualTo((0, 4)));
			Assert.That(session.Status(9), Is.EqualTo(OrderStatus.Accepted));
			AdvanceTo(session, 13);
			Assert.That(session.Status(0), Is.EqualTo(OrderStatus.AtDepot));
			Assert.That(session.Status(2), Is.EqualTo(OrderStatus.Delivered));
			Assert.That(session.Payout(0), Is.Zero);
		}

		[Test]
		public void OutboundCargoOccupiesTheDepotUntilRemotePickup()
		{
			CompanySnapshot save = DispatchSession.NewCompany();
			save.ridgeDepot = true;
			save.tick = 1;
			save.orders[1] = OrderStatus.AtDepot;
			save.via[1] = DispatchSession.Ridge;
			save.readyAt[1] = 1;
			DispatchSession session = new(save);

			Assert.That(session.Dispatch(1, 0), Is.True);
			DispatchSession restored = new(session.Capture());
			AdvanceTo(restored, 10);
			Assert.That(restored.DepotStock(DispatchSession.Ridge), Is.EqualTo((3, 0)));
			Assert.That(restored.Advance(), Is.True);
			Assert.That(restored.DepotStock(DispatchSession.Ridge), Is.EqualTo((0, 0)));
		}

		private static void AdvanceTo(DispatchSession session, int tick)
		{
			while (session.Tick < tick)
				session.Advance();
		}
	}
}
