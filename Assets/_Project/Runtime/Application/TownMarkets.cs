using System;
using System.Collections.Generic;
using RDTransport.Core;

namespace RDTransport.Application
{
	/// <summary>The live stock and demand of every town, restored from a save and written back to it.</summary>
	internal sealed class TownMarkets
	{
		private readonly TownStock[] _stocks = new TownStock[TradeCatalog.Supplies.Count];
		private readonly TownDemand[] _demands = new TownDemand[TradeCatalog.Demands.Count];
		private readonly Dictionary<int, TownStock>[] _byTown = new Dictionary<int, TownStock>[Region.Towns.Count];

		internal TownMarkets(CompanySnapshot save)
		{
			for (int town = 0; town < _byTown.Length; town++)
				_byTown[town] = new Dictionary<int, TownStock>();

			for (int index = 0; index < _stocks.Length; index++)
			{
				Supply supply = TradeCatalog.Supplies[index];
				_stocks[index] = new TownStock(supply.Production, save.stocks[index].pallets, save.stocks[index].progress);
				_byTown[supply.Town].Add(supply.Good, _stocks[index]);
			}

			for (int index = 0; index < _demands.Length; index++)
				_demands[index] = new TownDemand(TradeCatalog.Demands[index].Consumption, save.demands[index].sold, save.demands[index].progress);
		}

		internal IReadOnlyDictionary<int, TownStock> StocksAt(int town) => _byTown[town];

		/// <summary>The live demand, or null when the town does not buy the good.</summary>
		internal TownDemand DemandFor(int town, int good)
		{
			for (int index = 0; index < _demands.Length; index++)
			{
				if (TradeCatalog.Demands[index].Town == town && TradeCatalog.Demands[index].Good == good)
					return _demands[index];
			}

			return null;
		}

		internal void Advance()
		{
			foreach (TownStock stock in _stocks)
				stock.Advance(1);

			foreach (TownDemand demand in _demands)
				demand.Advance(1);
		}

		internal void WriteTo(CompanySnapshot save)
		{
			for (int index = 0; index < _stocks.Length; index++)
			{
				save.stocks[index].pallets = _stocks[index].Pallets;
				save.stocks[index].progress = _stocks[index].Progress;
			}

			for (int index = 0; index < _demands.Length; index++)
			{
				save.demands[index].sold = _demands[index].Sold;
				save.demands[index].progress = _demands[index].Progress;
			}
		}

		internal static void Reset(CompanySnapshot save)
		{
			save.stocks = new StockSnapshot[TradeCatalog.Supplies.Count];
			for (int index = 0; index < save.stocks.Length; index++)
			{
				Supply supply = TradeCatalog.Supplies[index];
				save.stocks[index] = new StockSnapshot { town = supply.Town, good = supply.Good, pallets = supply.StartPallets };
			}

			save.demands = new DemandSnapshot[TradeCatalog.Demands.Count];
			for (int index = 0; index < save.demands.Length; index++)
			{
				Demand demand = TradeCatalog.Demands[index];
				save.demands[index] = new DemandSnapshot { town = demand.Town, good = demand.Good };
			}
		}

		/// <summary>Keeps what the save knows about each town and good, cut to the current caps. New entries get start values.</summary>
		internal static void MatchCatalog(CompanySnapshot save)
		{
			StockSnapshot[] stocks = save.stocks;
			DemandSnapshot[] demands = save.demands;
			Reset(save);
			for (int index = 0; index < save.stocks.Length; index++)
			{
				Supply supply = TradeCatalog.Supplies[index];
				int saved = Array.FindIndex(stocks, stock => stock.town == supply.Town && stock.good == supply.Good);
				if (saved < 0)
					continue;

				save.stocks[index] = stocks[saved];
				if (stocks[saved].pallets >= supply.Production.Cap)
				{
					save.stocks[index].pallets = supply.Production.Cap;
					save.stocks[index].progress = 0;
				}
				else
				{
					save.stocks[index].progress = Math.Min(stocks[saved].progress, supply.Production.TicksPerPallet - 1);
				}
			}

			for (int index = 0; index < save.demands.Length; index++)
			{
				Demand demand = TradeCatalog.Demands[index];
				int saved = Array.FindIndex(demands, entry => entry.town == demand.Town && entry.good == demand.Good);
				if (saved < 0)
					continue;

				save.demands[index] = demands[saved];
				save.demands[index].sold = Math.Min(demands[saved].sold, demand.Consumption.SaturatedAt);
				save.demands[index].progress = Math.Min(demands[saved].progress, demand.Consumption.TicksPerPallet - 1);
			}
		}

		internal static bool IsValid(CompanySnapshot save)
		{
			if (save.stocks?.Length != TradeCatalog.Supplies.Count || save.demands?.Length != TradeCatalog.Demands.Count)
				return false;

			for (int index = 0; index < save.stocks.Length; index++)
			{
				StockSnapshot stock = save.stocks[index];
				Supply supply = TradeCatalog.Supplies[index];
				if (stock.town != supply.Town || stock.good != supply.Good || !supply.Production.Allows(stock.pallets, stock.progress))
					return false;
			}

			for (int index = 0; index < save.demands.Length; index++)
			{
				DemandSnapshot saved = save.demands[index];
				Demand demand = TradeCatalog.Demands[index];
				if (saved.town != demand.Town || saved.good != demand.Good || !demand.Consumption.Allows(saved.sold, saved.progress))
					return false;
			}

			return true;
		}
	}
}
