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
	public sealed class ColdFreightSaveTests
	{
		private const int Seafood = 12;

		[UnityTest]
		public IEnumerator ColdLineAndTransferSurviveTwoReloads()
		{
			yield return Complete(CheckColdLineAsync());
		}

		[UnityTest]
		public IEnumerator VersionTwoKeepsExistingLinesAndStartsNewOffersAtMigrationTick()
		{
			yield return Complete(CheckMigrationAsync());
		}

		private static async Awaitable CheckColdLineAsync()
		{
			string directory = NewTestDirectory();
			try
			{
				CompanySnapshot initial = DispatchSession.NewCompany();
				initial.ridgeDepot = true;
				initial.trucks = new[] { new TruckSnapshot(), new TruckSnapshot { type = Region.Reefer } };
				DispatchSession session = new(initial);
				Assert.That(session.InstallColdStorage(DispatchSession.Ridge), Is.True);
				Assert.That(session.Accept(Seafood) && session.SetTransfer(Seafood, DispatchSession.Ridge), Is.True);
				Assert.That(session.StartLine(1, DispatchSession.Ridge, 15, false), Is.True);
				session.Advance();
				CancellationToken token = CancellationToken.None;
				await new CompanySave(directory).WriteAsync(session.Capture(), token);

				DispatchSession active = new(await new CompanySave(directory).LoadAsync(token));
				Assert.That(active.HasColdStorage(DispatchSession.Ridge), Is.True);
				Assert.That(active.Truck(1).type, Is.EqualTo(Region.Reefer));
				Assert.That(active.Truck(1).Line.nextDeparture, Is.EqualTo(16));
				Assert.That(active.DepotStock(DispatchSession.Ridge, CargoClass.Chilled), Is.EqualTo((0, 4)));
				Assert.That(active.DepotStock(DispatchSession.Ridge), Is.EqualTo((0, 0)));
				AdvanceTo(active, 12);
				await new CompanySave(directory).WriteAsync(active.Capture(), token);

				DispatchSession queued = new(await new CompanySave(directory).LoadAsync(token));
				Assert.That(queued.Status(Seafood), Is.EqualTo(OrderStatus.AtDepot));
				Assert.That(queued.ReadyAt(Seafood), Is.EqualTo(15));
				Assert.That(queued.DepotStock(DispatchSession.Ridge, CargoClass.Chilled), Is.EqualTo((4, 0)));
				Assert.That(queued.StopLine(1), Is.True);
				AdvanceTo(queued, 15);
				Assert.That(queued.Dispatch(Seafood, 0), Is.False);
				Assert.That(queued.Dispatch(Seafood, 1), Is.True);
				AdvanceTo(queued, 25);
				Assert.That(queued.Payout(Seafood), Is.EqualTo(390));
				Assert.That(queued.Cash, Is.EqualTo(750));
			}
			finally
			{
				DeleteTestDirectory(directory);
			}
		}

		private static async Awaitable CheckMigrationAsync()
		{
			string directory = NewTestDirectory();
			try
			{
				CompanySnapshot initial = DispatchSession.NewCompany();
				initial.tick = 400;
				initial.orders[0] = OrderStatus.Accepted;
				DispatchSession session = new(initial);
				Assert.That(session.StartLine(0, 1, 15, false), Is.True);

				CompanySnapshot legacy = session.Capture();
				legacy.version = 2;
				Array.Resize(ref legacy.orders, 12);
				Array.Resize(ref legacy.payouts, 12);
				Array.Resize(ref legacy.via, 12);
				Array.Resize(ref legacy.readyAt, 12);
				CancellationToken token = CancellationToken.None;
				await new CompanySave(directory).WriteAsync(legacy, token);
				DispatchSession migrated = new(await new CompanySave(directory).LoadAsync(token));

				Assert.That(migrated.Status(0), Is.EqualTo(OrderStatus.Accepted));
				Assert.That(migrated.Truck(0).Line.nextDeparture, Is.EqualTo(401));
				Assert.That(migrated.Deadline(0), Is.EqualTo(45));
				Assert.That(migrated.Deadline(Seafood), Is.EqualTo(550));
				Assert.That(migrated.Expired(Seafood), Is.False);
				Assert.That(migrated.Accept(Seafood), Is.True);
				migrated.Advance();
				Assert.That(migrated.Truck(0).Carries(0), Is.True);
				Assert.That(migrated.Truck(0).Carries(Seafood), Is.False);
			}
			finally
			{
				DeleteTestDirectory(directory);
			}
		}

		private static IEnumerator Complete(Awaitable operation)
		{
			Awaitable.Awaiter pending = operation.GetAwaiter();
			while (!pending.IsCompleted)
				yield return null;

			pending.GetResult();
		}

		private static void AdvanceTo(DispatchSession session, long tick)
		{
			while (session.Tick < tick)
				session.Advance();
		}

		private static string NewTestDirectory()
		{
			return Path.Combine(Path.GetTempPath(), "RDTransport-cold-" + Guid.NewGuid().ToString("N"));
		}

		private static void DeleteTestDirectory(string directory)
		{
			if (!Directory.Exists(directory))
				return;

			foreach (string file in Directory.EnumerateFiles(directory))
				File.Delete(file);

			Directory.Delete(directory);
		}
	}
}
