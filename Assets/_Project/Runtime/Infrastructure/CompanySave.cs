using System.IO;
using System.Threading;
using RD.Save;
using RDTransport.Application;
using UnityEngine;

namespace RDTransport.Infrastructure
{
	public sealed class CompanySave
	{
		private const string Slot = "company";
		private readonly SaveStore _store;

		public CompanySave(string directory)
		{
			_store = new SaveStore(directory);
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

		private static void Validate(CompanySnapshot snapshot)
		{
			DispatchSession.UpgradeVersionOne(snapshot);
			DispatchSession.UpgradeVersionTwo(snapshot);
			DispatchSession.UpgradeVersionThree(snapshot);
			if (!DispatchSession.IsValid(snapshot))
				throw new InvalidSaveDataException("The company save has an unsupported version or invalid dispatch data.");
		}
	}
}
