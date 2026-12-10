using NUnit.Framework;
using RDTransport.Application;
using RDTransport.Core;

namespace RDTransport.Tests
{
	public sealed class UpgradeTests
	{
		[Test]
		public void DepotUpgradesRequireAnOpenDepotAndIndependentColdInstallation()
		{
			DispatchSession session = new(DispatchSession.NewCompany());
			Assert.That(session.UpgradeDepot(DispatchSession.Ridge, DepotUpgrade.DryStorage), Is.False);
			Assert.That(session.UpgradeDepot(Region.Home, DepotUpgrade.ColdStorage), Is.False);
			Assert.That(session.Cash, Is.EqualTo(700));

			Assert.That(session.UpgradeDepot(Region.Home, DepotUpgrade.DryStorage), Is.True);
			Assert.That(session.StorageCapacity(Region.Home, CargoClass.Dry), Is.EqualTo(20));
			Assert.That(session.StorageCapacity(Region.Home, CargoClass.Chilled), Is.Zero);
			Assert.That(session.InstallColdStorage(Region.Home), Is.True);
			Assert.That(session.UpgradeDepot(Region.Home, DepotUpgrade.ColdStorage), Is.True);
			Assert.That(session.StorageCapacity(Region.Home, CargoClass.Chilled), Is.EqualTo(11));
			Assert.That(session.StorageCapacity(Region.Home, CargoClass.Dry), Is.EqualTo(20));
			Assert.That(session.DepotOffer(Region.Home, DepotUpgrade.Handling).Current, Is.EqualTo(3));
			Assert.That(session.Cash, Is.EqualTo(230));
		}

		[Test]
		public void LargerColdWarehouseAllowsAnotherReservationWithoutChangingDryCapacity()
		{
			CompanySnapshot initial = DispatchSession.NewCompany();
			initial.ridgeDepot = true;
			initial.ridgeColdStorage = true;
			initial.trucks = new[] { new TruckSnapshot(), new TruckSnapshot { type = Region.Reefer } };
			DispatchSession session = new(initial);
			Assert.That(session.Accept(12) && session.SetTransfer(12, DispatchSession.Ridge) && session.Dispatch(12, 1), Is.True);
			AdvanceTo(session, 10);
			Assert.That(session.Accept(14) && session.SetTransfer(14, DispatchSession.Ridge), Is.True);
			Assert.That(session.Dispatch(14, 1), Is.False);

			Assert.That(session.UpgradeDepot(DispatchSession.Ridge, DepotUpgrade.ColdStorage), Is.True);
			Assert.That(session.Dispatch(14, 1), Is.True);
			Assert.That(session.DepotStock(DispatchSession.Ridge, CargoClass.Chilled), Is.EqualTo((4, 5)));
			Assert.That(session.StorageCapacity(DispatchSession.Ridge, CargoClass.Dry), Is.EqualTo(12));
			Assert.That(DispatchSession.IsValid(session.Capture()), Is.True);
		}

		[Test]
		public void HandlingUpgradePreservesAnExistingReadyTimeAndSpeedsUpTheNextLoad()
		{
			CompanySnapshot initial = DispatchSession.NewCompany();
			initial.ridgeDepot = true;
			initial.ridgeColdStorage = true;
			initial.trucks = new[] { new TruckSnapshot(), new TruckSnapshot { type = Region.Reefer } };
			DispatchSession session = new(initial);
			Assert.That(session.Accept(0) && session.SetTransfer(0, DispatchSession.Ridge) && session.Dispatch(0, 0), Is.True);
			AdvanceTo(session, 10);
			Assert.That(session.ReadyAt(0), Is.EqualTo(13));
			Assert.That(session.UpgradeDepot(DispatchSession.Ridge, DepotUpgrade.Handling), Is.True);
			Assert.That(session.ReadyAt(0), Is.EqualTo(13));

			Assert.That(session.Accept(14) && session.SetTransfer(14, DispatchSession.Ridge) && session.Dispatch(14, 1), Is.True);
			AdvanceTo(session, 20);
			Assert.That(session.ReadyAt(14), Is.EqualTo(22));
			Assert.That(session.ReadyAt(0), Is.EqualTo(13));
		}

		[Test]
		public void CapacityUpgradesEnableManualDispatchAndCannotExceedLevelTwo()
		{
			DispatchSession session = new(DispatchSession.NewCompany());
			Assert.That(session.Accept(10), Is.True);
			Assert.That(session.Dispatch(10, 0), Is.False);
			Assert.That(session.UpgradeTruck(0, TruckUpgrade.Capacity), Is.True);
			Assert.That(session.Dispatch(10, 0), Is.False);
			Assert.That(session.UpgradeTruck(0, TruckUpgrade.Capacity), Is.True);
			Assert.That(session.UpgradeTruck(0, TruckUpgrade.Capacity), Is.False);
			Assert.That(DispatchSession.TruckCapacity(session.Truck(0)), Is.EqualTo(10));
			Assert.That(session.Dispatch(10, 0), Is.True);
			Assert.That(DispatchSession.IsValid(session.Capture()), Is.True);
		}

		[Test]
		public void UpgradedLineLoadsExtraCargoAndUsesTheQuotedEtaAndCost()
		{
			CompanySnapshot initial = DispatchSession.NewCompany();
			initial.ridgeDepot = true;
			initial.orders[1] = OrderStatus.Delivered;
			initial.payouts[1] = 180;
			initial.cash = 800;
			DispatchSession session = new(initial);
			Assert.That(session.UpgradeTruck(0, TruckUpgrade.Capacity), Is.True);
			Assert.That(session.UpgradeTruck(0, TruckUpgrade.Capacity), Is.True);
			Assert.That(session.UpgradeTruck(0, TruckUpgrade.Speed), Is.True);
			Assert.That(session.UpgradeTruck(0, TruckUpgrade.Economy), Is.True);
			Assert.That(session.Accept(0) && session.SetTransfer(0, DispatchSession.Ridge) && session.Accept(2), Is.True);
			Assert.That(session.StartLine(0, DispatchSession.Ridge, 15, false), Is.True);

			(DispatchQuote quote, int loads, LineStatus status) = session.PreviewLine(0);
			Assert.That(loads, Is.EqualTo(2));
			Assert.That(status, Is.EqualTo(LineStatus.Departed));
			Assert.That(quote.Cost, Is.EqualTo(79));
			Assert.That(quote.Arrival, Is.EqualTo(10));
			session.Advance();
			Assert.That(session.Truck(0).Cargo(), Is.EqualTo(new[] { 0, 2 }));
			Assert.That(session.Cash, Is.EqualTo(21));
		}

		[Test]
		public void RegularBackhaulUsesUpgradedSpeedAndRoadCost()
		{
			DispatchSession session = new(DispatchSession.NewCompany());
			Assert.That(session.UpgradeTruck(0, TruckUpgrade.Speed) && session.UpgradeTruck(0, TruckUpgrade.Economy), Is.True);
			Assert.That(session.Accept(0) && session.Accept(1), Is.True);
			Assert.That(session.StartLine(0, 1, 11, false), Is.True);
			DispatchQuote quote = session.PreviewLine(0).Quote;
			Assert.That(quote.Arrival, Is.EqualTo(12));
			Assert.That(quote.Delivery.SegmentTicks, Is.EqualTo(new[] { 11 }));
			Assert.That(quote.Cost, Is.EqualTo(72));

			session.Advance();
			Assert.That(session.UpgradeTruck(0, TruckUpgrade.Speed), Is.False);
			AdvanceTo(session, 12);
			Assert.That(session.Status(0), Is.EqualTo(OrderStatus.Delivered));
			Assert.That(session.Status(1), Is.EqualTo(OrderStatus.InTransit));
			AdvanceTo(session, 23);
			Assert.That(session.Cash, Is.EqualTo(756));
		}

		[Test]
		public void ManualTripUsesImprovedRoadCostAndSpeedInBothPartsOfTheQuote()
		{
			DispatchSession session = new(DispatchSession.NewCompany());
			Assert.That(session.UpgradeTruck(0, TruckUpgrade.Speed) && session.UpgradeTruck(0, TruckUpgrade.Economy), Is.True);
			Assert.That(session.Accept(1), Is.True);
			DispatchQuote quote = session.Quote(1, 0);
			Assert.That(quote.Pickup.Ticks, Is.EqualTo(11));
			Assert.That(quote.Delivery.Ticks, Is.EqualTo(11));
			Assert.That(quote.Cost, Is.EqualTo(144));
			Assert.That(session.Dispatch(1, 0), Is.True);
			AdvanceTo(session, 21);
			Assert.That(session.Status(1), Is.EqualTo(OrderStatus.InTransit));
			AdvanceTo(session, 22);
			Assert.That(session.Cash, Is.EqualTo(456));
		}

		private static void AdvanceTo(DispatchSession session, int tick)
		{
			while (session.Tick < tick)
				session.Advance();
		}
	}
}
