using System;
using System.Collections.Generic;

namespace RDTransport.Core
{
	/// <summary>
	/// How a town buys one good: FullPricePallets at full price, then StepPercent less for each extra pallet. One pallet
	/// of demand returns every TicksPerPallet game minutes.
	/// </summary>
	public sealed record Consumption(int FullPricePallets, int TicksPerPallet, int StepPercent)
	{
		/// <summary>The lowest price a town pays, in percent of the full price.</summary>
		public const int FloorPercent = 40;

		/// <summary>Sold pallets after which the price is at the floor and more sales no longer delay the recovery.</summary>
		public int SaturatedAt => FullPricePallets + (100 - FloorPercent + StepPercent - 1) / StepPercent - 1;

		/// <summary>Whether a town with this demand can hold the given state.</summary>
		public bool Allows(int sold, int progress) =>
			sold >= 0 && sold <= SaturatedAt && progress >= 0 && progress < TicksPerPallet && (sold > 0 || progress == 0);
	}

	/// <summary>Pallets in a row that a town buys at the same price.</summary>
	public readonly record struct PriceStep(int Pallets, int Price);

	/// <summary>What a town still wants of one good and what it pays for the next pallets.</summary>
	public sealed class TownDemand
	{
		private readonly Consumption _consumption;

		public TownDemand(Consumption consumption, int sold = 0, int progress = 0)
		{
			if (consumption.FullPricePallets <= 0 || consumption.TicksPerPallet <= 0
				|| consumption.StepPercent <= 0 || consumption.StepPercent > 100 - Consumption.FloorPercent)
				throw new ArgumentOutOfRangeException(nameof(consumption));

			if (!consumption.Allows(sold, progress))
				throw new ArgumentOutOfRangeException(nameof(sold));

			_consumption = consumption;
			Sold = sold;
			Progress = progress;
		}

		/// <summary>Pallets sold and not yet used up by the town.</summary>
		public int Sold { get; private set; }

		/// <summary>Game minutes already spent on using up the next pallet.</summary>
		public int Progress { get; private set; }

		/// <summary>Pallets the town still buys at full price.</summary>
		public int Remaining => Math.Max(0, _consumption.FullPricePallets - Sold);

		/// <summary>Price of one pallet, in percent, after the given number of further sales.</summary>
		public int PricePercent(int pallet = 0)
		{
			if (pallet < 0)
				throw new ArgumentOutOfRangeException(nameof(pallet));

			long extra = (long)Sold + pallet - _consumption.FullPricePallets + 1;
			return extra <= 0 ? 100 : (int)Math.Max(Consumption.FloorPercent, 100 - extra * _consumption.StepPercent);
		}

		/// <summary>Prices of the next pallets, in the order of sale. Equal prices in a row form one step.</summary>
		public IReadOnlyList<PriceStep> Steps(int pallets, int basePrice)
		{
			List<PriceStep> steps = new();
			for (int pallet = 0; pallet < pallets; pallet++)
			{
				int price = Quote(pallet + 1, basePrice) - Quote(pallet, basePrice);
				if (steps.Count > 0 && steps[^1].Price == price)
					steps[^1] = new PriceStep(steps[^1].Pallets + 1, price);
				else
					steps.Add(new PriceStep(1, price));
			}

			return steps;
		}

		/// <summary>Income for the given pallets without selling them. Each pallet's price is rounded down.</summary>
		public int Quote(int pallets, int basePrice)
		{
			if (pallets < 0)
				throw new ArgumentOutOfRangeException(nameof(pallets));

			if (basePrice < 0)
				throw new ArgumentOutOfRangeException(nameof(basePrice));

			long income = 0;
			for (int pallet = 0; pallet < pallets; pallet++)
				income += (long)basePrice * PricePercent(pallet) / 100;

			return checked((int)income);
		}

		/// <summary>Sells the pallets and returns the same income as <see cref="Quote"/>.</summary>
		public int Sell(int pallets, int basePrice)
		{
			int income = Quote(pallets, basePrice);
			Sold = (int)Math.Min(_consumption.SaturatedAt, (long)Sold + pallets);
			return income;
		}

		/// <summary>An independent copy for forecasts.</summary>
		public TownDemand Copy() => new(_consumption, Sold, Progress);

		/// <summary>Lets the town use up sold pallets for the given time.</summary>
		public void Advance(int ticks)
		{
			if (ticks < 0)
				throw new ArgumentOutOfRangeException(nameof(ticks));

			long worked = (long)Progress + ticks;
			int used = (int)Math.Min(Sold, worked / _consumption.TicksPerPallet);
			Sold -= used;
			Progress = Sold == 0 ? 0 : (int)(worked % _consumption.TicksPerPallet);
		}
	}
}
