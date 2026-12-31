using System;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using RD.Save;
using RDTransport.Application;
using RDTransport.Core;
using UnityEngine;

namespace RDTransport.Infrastructure
{
	public sealed class CompanySave
	{
		private const string Slot = "company";
		private readonly string _directory;
		private readonly FileSaveStorage _storage;
		private readonly UnityJsonSaveSerializer _serializer = new();
		private readonly SaveStore _store;

		public static string DefaultDirectory => Path.Combine(UnityEngine.Application.persistentDataPath, "Dispatch");

		public CompanySave(string directory)
		{
			_directory = Path.GetFullPath(directory);
			_storage = new FileSaveStorage(_directory);
			_store = new SaveStore(_storage, _serializer);
		}

		public string MoveDamagedSaveAside()
		{
			string primaryPath = Path.Combine(_directory, Slot + ".json");
			string backupPath = primaryPath + ".bak";
			if (!File.Exists(primaryPath) && !File.Exists(backupPath))
				return null;

			string archiveDirectory = Path.Combine(_directory, "Damaged-" +
				DateTime.UtcNow.ToString("yyyyMMdd-HHmmssfff", CultureInfo.InvariantCulture) + "-" + Guid.NewGuid().ToString("N"));
			Directory.CreateDirectory(archiveDirectory);
			MoveIfExists(primaryPath, archiveDirectory);
			MoveIfExists(backupPath, archiveDirectory);
			return archiveDirectory;
		}

		public async Awaitable<CompanySnapshot> LoadAsync(CancellationToken cancellationToken)
		{
			try
			{
				return await _store.LoadAsync<CompanySnapshot>(Slot, Validate, cancellationToken);
			}
			catch (FileNotFoundException)
			{
				return DispatchSession.NewCompany();
			}
		}

		public Awaitable WriteAsync(CompanySnapshot snapshot, CancellationToken cancellationToken)
		{
			return _store.SaveAsync(Slot, snapshot, cancellationToken);
		}

		// Blocks until the snapshot is on disk, because the main loop stops when the app is suspended.
		// The pool thread keeps the queued write independent of the main thread.
		public bool WriteBeforeSuspend(CompanySnapshot snapshot, TimeSpan timeout)
		{
			string payload = _serializer.Serialize(snapshot);
			Task write = Task.Run(async () => await _storage.WriteAsync(Slot, payload));
			return write.Wait(timeout);
		}

		private static void Validate(CompanySnapshot snapshot)
		{
			if (snapshot != null && string.IsNullOrEmpty(snapshot.territoryId))
				snapshot.territoryId = Region.AlderCoast;

			CompanySaveRules.UpgradeVersionOne(snapshot);
			CompanySaveRules.UpgradeVersionTwo(snapshot);
			CompanySaveRules.UpgradeVersionThree(snapshot);
			CompanySaveRules.UpgradeVersionFour(snapshot);
			CompanySaveRules.UpgradeVersionFive(snapshot);
			CompanySaveRules.MatchTradeCatalog(snapshot);
			// Status 5 was the clock-limit refusal in older saves.
			if (snapshot?.trucks != null)
			{
				foreach (TruckSnapshot truck in snapshot.trucks)
				{
					if (truck?.line != null && (int)truck.line.status == 5)
						truck.line.status = LineStatus.Scheduled;
				}
			}

			if (!CompanySaveRules.IsValid(snapshot))
				throw new InvalidSaveDataException("The company save has an unsupported version or invalid dispatch data.");
		}

		private static void MoveIfExists(string sourcePath, string destinationDirectory)
		{
			if (File.Exists(sourcePath))
				File.Move(sourcePath, Path.Combine(destinationDirectory, Path.GetFileName(sourcePath)));
		}
	}
}
