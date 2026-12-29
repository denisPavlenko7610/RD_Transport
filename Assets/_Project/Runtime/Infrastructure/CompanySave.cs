using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using RD.Save;
using RDTransport.Application;
using UnityEngine;

namespace RDTransport.Infrastructure
{
	public sealed class CompanySave
	{
		private const string Slot = "company";
		private readonly FileSaveStorage _storage;
		private readonly UnityJsonSaveSerializer _serializer = new();
		private readonly SaveStore _store;

		public CompanySave(string directory)
		{
			_storage = new FileSaveStorage(directory);
			_store = new SaveStore(_storage, _serializer);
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
			CompanySaveRules.UpgradeVersionOne(snapshot);
			CompanySaveRules.UpgradeVersionTwo(snapshot);
			CompanySaveRules.UpgradeVersionThree(snapshot);
			if (!CompanySaveRules.IsValid(snapshot))
				throw new InvalidSaveDataException("The company save has an unsupported version or invalid dispatch data.");
		}
	}
}
