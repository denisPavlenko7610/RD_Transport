using System;
using System.Collections;
using System.IO;
using System.Threading;
using NUnit.Framework;
using RD.Save;
using RDTransport.Application;
using RDTransport.Infrastructure;
using UnityEngine;
using UnityEngine.TestTools;

namespace RDTransport.Tests
{
	public sealed class CompanySaveTests
	{
		[UnityTest]
		public IEnumerator SaveRoundTripPreservesActiveTruckAndSettlesOnce()
		{
			string directory = Path.Combine(Path.GetTempPath(), "RDTransport-test-" + Guid.NewGuid().ToString("N"));
			try
			{
				CancellationToken token = CancellationToken.None;
				CompanySave writer = new(directory);
				Awaitable<CompanySnapshot>.Awaiter newSave = writer.LoadAsync(token).GetAwaiter();
				while (!newSave.IsCompleted)
					yield return null;

				DispatchSession before = new(newSave.GetResult());
				Assert.That(before.Accept(0), Is.True);
				Assert.That(before.Dispatch(0, 0), Is.True);
				before.Advance();

				Awaitable.Awaiter saved = writer.WriteAsync(before.Capture(), token).GetAwaiter();
				while (!saved.IsCompleted)
					yield return null;

				saved.GetResult();
				CompanySave reader = new(directory);
				Awaitable<CompanySnapshot>.Awaiter loaded = reader.LoadAsync(token).GetAwaiter();
				while (!loaded.IsCompleted)
					yield return null;

				DispatchSession restored = new(loaded.GetResult());
				Assert.That(restored.Tick, Is.EqualTo(1));
				Assert.That(restored.Cash, Is.EqualTo(620));
				Assert.That(restored.Truck(0).order, Is.EqualTo(0));
				Assert.That(restored.Status(0), Is.EqualTo(OrderStatus.InTransit));

				while (restored.Tick < 13)
					restored.Advance();

				Assert.That(restored.Status(0), Is.EqualTo(OrderStatus.Delivered));
				Assert.That(restored.Cash, Is.EqualTo(920));
			}
			finally
			{
				if (Directory.Exists(directory))
				{
					foreach (string file in Directory.EnumerateFiles(directory))
						File.Delete(file);

					Directory.Delete(directory);
				}
			}
		}

		[UnityTest]
		public IEnumerator DamagedSaveCanBeRetriedAndArchivedBeforeStartingOver()
		{
			string directory = Path.Combine(Path.GetTempPath(), "RDTransport-damaged-" + Guid.NewGuid().ToString("N"));
			string primaryPath = Path.Combine(directory, "company.json");
			string backupPath = primaryPath + ".bak";
			const string damagedPrimary = "damaged primary";
			const string damagedBackup = "damaged backup";
			Directory.CreateDirectory(directory);
			File.WriteAllText(primaryPath, damagedPrimary);
			File.WriteAllText(backupPath, damagedBackup);
			try
			{
				CompanySave save = new(directory);
				Awaitable<CompanySnapshot>.Awaiter firstLoad = save.LoadAsync(CancellationToken.None).GetAwaiter();
				while (!firstLoad.IsCompleted)
					yield return null;

				Assert.Throws<InvalidSaveDataException>(() => firstLoad.GetResult());

				Awaitable<CompanySnapshot>.Awaiter retry = save.LoadAsync(CancellationToken.None).GetAwaiter();
				while (!retry.IsCompleted)
					yield return null;

				Assert.Throws<InvalidSaveDataException>(() => retry.GetResult());

				string archiveDirectory = save.MoveDamagedSaveAside();
				Assert.That(archiveDirectory, Is.Not.Null.And.Not.Empty);
				Assert.That(File.Exists(primaryPath), Is.False);
				Assert.That(File.Exists(backupPath), Is.False);
				Assert.That(File.ReadAllText(Path.Combine(archiveDirectory, "company.json")), Is.EqualTo(damagedPrimary));
				Assert.That(File.ReadAllText(Path.Combine(archiveDirectory, "company.json.bak")), Is.EqualTo(damagedBackup));

				Awaitable<CompanySnapshot>.Awaiter newCompany = save.LoadAsync(CancellationToken.None).GetAwaiter();
				while (!newCompany.IsCompleted)
					yield return null;

				CompanySnapshot snapshot = newCompany.GetResult();
				Assert.That(snapshot.version, Is.EqualTo(CompanySnapshot.CurrentVersion));

				Awaitable.Awaiter write = save.WriteAsync(snapshot, CancellationToken.None).GetAwaiter();
				while (!write.IsCompleted)
					yield return null;

				write.GetResult();
				Assert.That(File.Exists(primaryPath), Is.True);
				Assert.That(File.ReadAllText(Path.Combine(archiveDirectory, "company.json")), Is.EqualTo(damagedPrimary));
				Assert.That(File.ReadAllText(Path.Combine(archiveDirectory, "company.json.bak")), Is.EqualTo(damagedBackup));
			}
			finally
			{
				if (Directory.Exists(directory))
					Directory.Delete(directory, true);
			}
		}

		[UnityTest]
		public IEnumerator OldSaveUpgradesAndKeepsAnActiveTrip()
		{
			string directory = Path.Combine(Path.GetTempPath(), "RDTransport-legacy-" + Guid.NewGuid().ToString("N"));
			Directory.CreateDirectory(directory);
			string legacyPath = Path.Combine(directory, "company.json");
			try
			{
				File.WriteAllText(legacyPath,
					@"{""version"":1,""cash"":620,""tick"":1,""orders"":[2,0,0,0,0,0,0,0,0,0,0,0],"+
					@"""payouts"":[0,0,0,0,0,0,0,0,0,0,0,0],""trucks"":[{""type"":0,""town"":0,""order"":0,""departure"":0}]}");
				CompanySave store = new(directory);
				Awaitable<CompanySnapshot>.Awaiter read = store.LoadAsync(CancellationToken.None).GetAwaiter();
				while (!read.IsCompleted)
					yield return null;

				CompanySnapshot snapshot = read.GetResult();
				Assert.That(snapshot.version, Is.EqualTo(CompanySnapshot.CurrentVersion));
				DispatchSession session = new(snapshot);
				Assert.That(session.Truck(0).Driving, Is.True);
				Assert.That(session.RidgeOpen, Is.False);
				while (session.Tick < 12)
					session.Advance();

				Assert.That(session.Cash, Is.EqualTo(920));
			}
			finally
			{
				File.Delete(legacyPath);
				Directory.Delete(directory);
			}
		}

		[UnityTest]
		public IEnumerator SaveRoundTripPreservesLineReservationAndDepotQueue()
		{
			string directory = Path.Combine(Path.GetTempPath(), "RDTransport-network-" + Guid.NewGuid().ToString("N"));
			try
			{
				CancellationToken token = CancellationToken.None;
				CompanySave store = new(directory);
				DispatchSession before = new(DispatchSession.NewCompany());
				Assert.That(before.Accept(0) && before.Dispatch(0, 0), Is.True);
				while (before.Tick < 12)
					before.Advance();

				Assert.That(before.OpenRidge() && before.Accept(1) && before.SetTransfer(1, DispatchSession.Ridge), Is.True);
				Assert.That(before.StartLine(0, DispatchSession.Ridge, 15, false), Is.True);
				before.Advance();

				Awaitable.Awaiter saved = store.WriteAsync(before.Capture(), token).GetAwaiter();
				while (!saved.IsCompleted)
					yield return null;

				saved.GetResult();
				Awaitable<CompanySnapshot>.Awaiter loaded = new CompanySave(directory).LoadAsync(token).GetAwaiter();
				while (!loaded.IsCompleted)
					yield return null;

				DispatchSession restored = new(loaded.GetResult());
				Assert.That(restored.RidgeOpen, Is.True);
				Assert.That(restored.Truck(0).Line.nextDeparture, Is.EqualTo(28));
				Assert.That(restored.DepotStock(DispatchSession.Ridge), Is.EqualTo((0, 3)));
				while (restored.Tick < 22)
					restored.Advance();

				Assert.That(restored.Status(1), Is.EqualTo(OrderStatus.AtDepot));
				Assert.That(restored.ReadyAt(1), Is.EqualTo(25));
				Assert.That(restored.Payout(1), Is.Zero);

				saved = store.WriteAsync(restored.Capture(), token).GetAwaiter();
				while (!saved.IsCompleted)
					yield return null;

				saved.GetResult();
				loaded = new CompanySave(directory).LoadAsync(token).GetAwaiter();
				while (!loaded.IsCompleted)
					yield return null;

				DispatchSession queued = new(loaded.GetResult());
				Assert.That(queued.DepotStock(DispatchSession.Ridge), Is.EqualTo((3, 0)));
				Assert.That(queued.ReadyAt(1), Is.EqualTo(25));
			}
			finally
			{
				if (Directory.Exists(directory))
				{
					foreach (string file in Directory.EnumerateFiles(directory))
						File.Delete(file);

					Directory.Delete(directory);
				}
			}
		}

		[UnityTest]
		public IEnumerator SuspendDuringARunningWriteKeepsTheLatestStateOnDisk()
		{
			string directory = Path.Combine(Path.GetTempPath(), "RDTransport-suspend-" + Guid.NewGuid().ToString("N"));
			try
			{
				CancellationToken token = CancellationToken.None;
				CompanySave store = new(directory);
				DispatchSession session = new(DispatchSession.NewCompany());
				Awaitable.Awaiter running = store.WriteAsync(session.Capture(), token).GetAwaiter();
				Assert.That(session.Accept(0) && session.Dispatch(0, 0), Is.True);
				session.Advance();

				Assert.That(store.WriteBeforeSuspend(session.Capture(), TimeSpan.FromSeconds(2)), Is.True);

				string payload = File.ReadAllText(Path.Combine(directory, "company.json"));
				CompanySnapshot onDisk = JsonUtility.FromJson<CompanySnapshot>(payload);
				Assert.That(onDisk.tick, Is.EqualTo(1));
				Assert.That(onDisk.orders[0], Is.EqualTo(OrderStatus.InTransit));

				while (!running.IsCompleted)
					yield return null;

				running.GetResult();
				Awaitable<CompanySnapshot>.Awaiter loaded = new CompanySave(directory).LoadAsync(token).GetAwaiter();
				while (!loaded.IsCompleted)
					yield return null;

				Assert.That(loaded.GetResult().tick, Is.EqualTo(1));
			}
			finally
			{
				if (Directory.Exists(directory))
				{
					foreach (string file in Directory.EnumerateFiles(directory))
						File.Delete(file);

					Directory.Delete(directory);
				}
			}
		}
	}
}
