using NUnit.Framework;
using RDTransport.Application;
using RDTransport.Core;

namespace RDTransport.Tests
{
	public sealed class ColdFreightTests
	{
		private const int Seafood = 12;
		private const int Dairy = 13;
		private const int Produce = 14;

		[Test]
		public void ManualDispatchRejectsBothDryVehiclesAndChargesTheReefer()
		{
			DispatchSession session = new(DispatchSession.NewCompany());
			Assert.That(session.Accept(Seafood), Is.True);
			Assert.That(session.Dispatch(Seafood, 0), Is.False);
			Assert.That(session.Cash, Is.EqualTo(CompanySnapshot.StartingCash));
			Assert.That(session.BuyTruck(Region.Reefer), Is.True);
			Assert.That(session.CountTrucks(Region.BoxTruck), Is.Zero);
			Assert.That(session.Quote(Seafood, 1).Cost, Is.EqualTo(100));
			Assert.That(session.Dispatch(Seafood, 1), Is.True);
			AdvanceTo(session, 13);

			Assert.That(session.Payout(Seafood), Is.EqualTo(390));
			Assert.That(session.Cash, Is.EqualTo(430));

			CompanySnapshot dryFleet = DispatchSession.NewCompany();
			dryFleet.trucks = new[] { new TruckSnapshot(), new TruckSnapshot { type = Region.BoxTruck } };
			session = new DispatchSession(dryFleet);
			Assert.That(session.Accept(Seafood), Is.True);
			Assert.That(session.Dispatch(Seafood, 1), Is.False);
			Assert.That(session.Status(Seafood), Is.EqualTo(OrderStatus.Accepted));
		}

		[Test]
		public void ColdTransfersRequireAnUpgradeAndReserveOnlyColdPallets()
		{
			DispatchSession session = WithReeferAndRidge();
			Assert.That(session.Accept(Seafood), Is.True);
			Assert.That(session.SetTransfer(Seafood, DispatchSession.Ridge), Is.False);
			Assert.That(session.InstallColdStorage(DispatchSession.Ridge), Is.True);
			Assert.That(session.StorageCapacity(DispatchSession.Ridge, CargoClass.Chilled), Is.EqualTo(6));

			Assert.That(session.SetTransfer(Seafood, DispatchSession.Ridge) && session.Dispatch(Seafood, 1), Is.True);
			Assert.That(session.DepotStock(DispatchSession.Ridge, CargoClass.Chilled), Is.EqualTo((0, 4)));
			Assert.That(session.Accept(0) && session.SetTransfer(0, DispatchSession.Ridge) && session.Dispatch(0, 0), Is.True);
			Assert.That(session.DepotStock(DispatchSession.Ridge), Is.EqualTo((0, 4)));
			AdvanceTo(session, 11);

			Assert.That(session.DepotStock(DispatchSession.Ridge, CargoClass.Chilled), Is.EqualTo((4, 0)));
			Assert.That(session.DepotStock(DispatchSession.Ridge), Is.EqualTo((4, 0)));
			Assert.That(session.Accept(Produce) && session.SetTransfer(Produce, DispatchSession.Ridge), Is.True);
			Assert.That(session.DispatchBlock(Produce, 1, session.Quote(Produce, 1)), Does.Contain("cold storage"));
			Assert.That(session.Dispatch(Produce, 1), Is.False);

			AdvanceTo(session, session.ReadyAt(Seafood));
			Assert.That(session.Dispatch(Seafood, 0), Is.False);
			Assert.That(session.Dispatch(Seafood, 1), Is.True);
			Assert.That(session.DepotStock(DispatchSession.Ridge, CargoClass.Chilled), Is.EqualTo((0, 0)));
			Assert.That(session.DepotStock(DispatchSession.Ridge), Is.EqualTo((4, 0)));
			AdvanceTo(session, session.ActiveTrip(session.Truck(1)).Arrival);
			Assert.That(session.Payout(Seafood), Is.EqualTo(390));
		}

		[Test]
		public void RegularLineSkipsColdFreightInDryTruckAndReeferLoadsTheBackhaul()
		{
			DispatchSession session = WithReeferAndRidge();
			Assert.That(session.Accept(Seafood) && session.Accept(Dairy), Is.True);
			Assert.That(session.StartLine(0, 1, 12, false), Is.True);
			session.Advance();
			Assert.That(session.Truck(0).Line.status, Is.EqualTo(LineStatus.ReeferRequired));
			Assert.That(session.Status(Seafood), Is.EqualTo(OrderStatus.Accepted));
			Assert.That(session.StopLine(0), Is.True);

			Assert.That(session.StartLine(1, 1, 13, false), Is.True);
			Assert.That(session.PreviewLine(1).Quote.Cost, Is.EqualTo(100));
			AdvanceTo(session, 15);
			Assert.That(session.Payout(Seafood), Is.EqualTo(390));
			Assert.That(session.Status(Dairy), Is.EqualTo(OrderStatus.InTransit));
			Assert.That(session.Truck(1).Carries(Dairy), Is.True);

			AdvanceTo(session, 28);
			Assert.That(session.Payout(Dairy), Is.EqualTo(345));
			Assert.That(session.Cash, Is.EqualTo(1235));
		}

		[Test]
		public void RegularLineDoesNotUseDryCapacityForAnOverflowingColdLoad()
		{
			DispatchSession session = WithReeferAndRidge();
			Assert.That(session.InstallColdStorage(DispatchSession.Ridge), Is.True);
			Assert.That(session.Accept(Seafood) && session.SetTransfer(Seafood, DispatchSession.Ridge), Is.True);
			Assert.That(session.Accept(Produce) && session.SetTransfer(Produce, DispatchSession.Ridge), Is.True);
			Assert.That(session.StartLine(1, DispatchSession.Ridge, 15, false), Is.True);

			session.Advance();
			Assert.That(session.Truck(1).Cargo(), Is.EqualTo(new[] { Seafood }));
			Assert.That(session.Status(Produce), Is.EqualTo(OrderStatus.Accepted));
			Assert.That(session.DepotStock(DispatchSession.Ridge, CargoClass.Chilled), Is.EqualTo((0, 4)));
			Assert.That(session.DepotStock(DispatchSession.Ridge), Is.EqualTo((0, 0)));
			Assert.That(session.Cash, Is.EqualTo(435));
		}

		[Test]
		public void ValidatorRejectsColdCargoOnDryTruckOrAtAnUnfittedDepot()
		{
			DispatchSession session = WithReeferAndRidge();
			Assert.That(session.InstallColdStorage(DispatchSession.Ridge), Is.True);
			Assert.That(session.Accept(Seafood) && session.SetTransfer(Seafood, DispatchSession.Ridge), Is.True);
			Assert.That(session.Dispatch(Seafood, 1), Is.True);
			CompanySnapshot snapshot = session.Capture();
			snapshot.trucks[1].type = Region.BoxTruck;
			Assert.That(CompanySaveRules.IsValid(snapshot), Is.False);

			AdvanceTo(session, 11);
			snapshot = session.Capture();
			Assert.That(CompanySaveRules.IsValid(snapshot), Is.True);
			snapshot.ridgeColdStorage = false;
			Assert.That(CompanySaveRules.IsValid(snapshot), Is.False);
		}

		private static DispatchSession WithReeferAndRidge()
		{
			CompanySnapshot snapshot = DispatchSession.NewCompany();
			snapshot.ridgeDepot = true;
			snapshot.trucks = new[] { new TruckSnapshot(), new TruckSnapshot { type = Region.Reefer } };
			return new DispatchSession(snapshot);
		}

		private static void AdvanceTo(DispatchSession session, long tick)
		{
			while (session.Tick < tick)
				session.Advance();
		}
	}
}
