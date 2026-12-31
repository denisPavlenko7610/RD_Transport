using System;
using System.Collections;
using System.IO;
using System.Threading;
using NUnit.Framework;
using RDTransport.Application;
using RDTransport.Core;
using RDTransport.Infrastructure;
using UnityEngine;
using UnityEngine.TestTools;

namespace RDTransport.Tests
{
	public sealed class UpgradeSaveTests
	{
		[UnityTest]
		public IEnumerator UpgradeLevelsAndScheduledTripSurviveReload()
		{
			yield return Complete(VerifyRoundTripAsync());
		}

		[UnityTest]
		public IEnumerator VersionThreeKeepsColdStorageAndAnActiveTrip()
		{
			yield return Complete(VerifyMigrationAsync());
		}

		private static async Awaitable VerifyRoundTripAsync()
		{
			string directory = TestDirectory();
			try
			{
				CompanySnapshot start = DispatchSession.NewCompany();
				start.cash = 1180;
				start.orders[0] = OrderStatus.Delivered;
				start.orders[1] = OrderStatus.Delivered;
				start.payouts[0] = 300;
				start.payouts[1] = 180;
				start.ridgeDepot = true;
				start.homeColdStorage = true;
				DispatchSession session = new(start);
				foreach (DepotUpgrade kind in Enum.GetValues(typeof(DepotUpgrade)))
					Assert.That(session.UpgradeDepot(Region.Home, kind), Is.True);

				foreach (TruckUpgrade kind in Enum.GetValues(typeof(TruckUpgrade)))
					Assert.That(session.UpgradeTruck(0, kind), Is.True);

				Assert.That(session.Accept(2), Is.True);
				Assert.That(session.StartLine(0, DispatchSession.Ridge, 15, false), Is.True);
				session.Advance();
				CancellationToken token = CancellationToken.None;
				await new CompanySave(directory).WriteAsync(session.Capture(), token);

				DispatchSession restored = new(await new CompanySave(directory).LoadAsync(token));
				Assert.That(restored.StorageCapacity(Region.Home, CargoClass.Dry), Is.EqualTo(20));
				Assert.That(restored.StorageCapacity(Region.Home, CargoClass.Chilled), Is.EqualTo(11));
				Assert.That(restored.DepotOffer(Region.Home, DepotUpgrade.Handling).Current, Is.EqualTo(2));
				Assert.That(restored.DepotOffer(DispatchSession.Ridge, DepotUpgrade.Handling).Current, Is.EqualTo(3));
				Assert.That(restored.TruckOffer(0, TruckUpgrade.Capacity).Current, Is.EqualTo(8));
				Assert.That(restored.TruckOffer(0, TruckUpgrade.Speed).Current, Is.EqualTo(115));
				Assert.That(restored.TruckOffer(0, TruckUpgrade.Economy).Current, Is.EqualTo(90));
				Assert.That(restored.Truck(0).Line.nextDeparture, Is.EqualTo(16));
				Assert.That(restored.ActiveTrip(restored.Truck(0)).Arrival, Is.EqualTo(10));
				Assert.That(restored.ActiveTrip(restored.Truck(0)).Cost, Is.EqualTo(59));
				Assert.That(restored.Cash, Is.EqualTo(211));

				while (restored.Tick < 10)
					restored.Advance();

				Assert.That(restored.Status(2), Is.EqualTo(OrderStatus.Delivered));
				Assert.That(restored.Cash, Is.EqualTo(466));
			}
			finally
			{
				RemoveTestDirectory(directory);
			}
		}

		private static async Awaitable VerifyMigrationAsync()
		{
			string directory = TestDirectory();
			try
			{
				DispatchSession session = new(DispatchSession.NewCompany());
				Assert.That(session.InstallColdStorage(Region.Home), Is.True);
				Assert.That(session.Accept(0) && session.Dispatch(0, 0), Is.True);
				session.Advance();

				CompanySnapshot legacy = session.Capture();
				legacy.version = 3;
				legacy.renewableOrders = null;
				const int versionThreeOrderCount = 16;
				Array.Resize(ref legacy.orders, versionThreeOrderCount);
				Array.Resize(ref legacy.payouts, versionThreeOrderCount);
				Array.Resize(ref legacy.via, versionThreeOrderCount);
				Array.Resize(ref legacy.readyAt, versionThreeOrderCount);
				CancellationToken token = CancellationToken.None;
				await new CompanySave(directory).WriteAsync(legacy, token);
				DispatchSession restored = new(await new CompanySave(directory).LoadAsync(token));

				Assert.That(restored.Capture().version, Is.EqualTo(CompanySnapshot.CurrentVersion));
				Assert.That(restored.StorageCapacity(Region.Home, CargoClass.Chilled), Is.EqualTo(8));
				Assert.That(restored.TruckOffer(0, TruckUpgrade.Speed).Level, Is.Zero);
				Assert.That(restored.ActiveTrip(restored.Truck(0)).Arrival, Is.EqualTo(12));
				Assert.That(restored.Cash, Is.EqualTo(460));
			}
			finally
			{
				RemoveTestDirectory(directory);
			}
		}

		private static IEnumerator Complete(Awaitable operation)
		{
			Awaitable.Awaiter task = operation.GetAwaiter();
			while (!task.IsCompleted)
				yield return null;

			task.GetResult();
		}

		private static string TestDirectory() =>
			Path.Combine(Path.GetTempPath(), "RDTransport-upgrade-" + Guid.NewGuid().ToString("N"));

		private static void RemoveTestDirectory(string directory)
		{
			if (!Directory.Exists(directory))
				return;

			foreach (string file in Directory.EnumerateFiles(directory))
				File.Delete(file);

			Directory.Delete(directory);
		}
	}
}
