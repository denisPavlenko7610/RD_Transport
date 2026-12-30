using System;

namespace RDTransport.Core
{
	/// <summary>How a town makes one good: one pallet every TicksPerPallet game minutes until Cap pallets wait.</summary>
	public sealed record Production(int Cap, int TicksPerPallet)
	{
		/// <summary>Whether a town with this production can hold the given state.</summary>
		public bool Allows(int pallets, int progress) =>
			pallets >= 0 && pallets <= Cap && progress >= 0 && progress < TicksPerPallet && (pallets < Cap || progress == 0);
	}

	/// <summary>Whole pallets of one good that wait in a town.</summary>
	public sealed class TownStock
	{
		private readonly Production _production;

		public TownStock(Production production, int pallets = 0, int progress = 0)
		{
			if (production.Cap <= 0 || production.TicksPerPallet <= 0)
				throw new ArgumentOutOfRangeException(nameof(production));

			if (!production.Allows(pallets, progress))
				throw new ArgumentOutOfRangeException(nameof(pallets));

			_production = production;
			Pallets = pallets;
			Progress = progress;
		}

		public int Pallets { get; private set; }

		/// <summary>Game minutes already spent on the next pallet. It stays at zero while the stock is full.</summary>
		public int Progress { get; private set; }

		/// <summary>Produces for the given time and returns the number of new pallets.</summary>
		public int Advance(int ticks)
		{
			if (ticks < 0)
				throw new ArgumentOutOfRangeException(nameof(ticks));

			long worked = (long)Progress + ticks;
			int room = _production.Cap - Pallets;
			int produced = (int)Math.Min(room, worked / _production.TicksPerPallet);
			Pallets += produced;
			Progress = produced == room ? 0 : (int)(worked % _production.TicksPerPallet);
			return produced;
		}

		/// <summary>Takes all requested pallets, or none when the town does not have them.</summary>
		public bool TryTake(int pallets)
		{
			if (pallets <= 0 || pallets > Pallets)
				return false;

			Pallets -= pallets;
			return true;
		}
	}
}
