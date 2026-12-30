using System;
using RDTransport.Core;

namespace RDTransport.Application
{
	public enum DepotUpgrade { DryStorage, ColdStorage, Handling }
	public enum TruckUpgrade { Capacity, Speed, Economy }

	[Serializable]
	public struct DepotLevels
	{
		public int dry;
		public int cold;
		public int handling;
	}

	[Serializable]
	public struct TruckLevels
	{
		public int capacity;
		public int speed;
		public int economy;
	}

	public readonly struct UpgradeOffer
	{
		public readonly int Level;
		public readonly int Current;
		public readonly int Next;
		public readonly int Price;
		public readonly bool Available;

		public UpgradeOffer(int level, int current, int next, int price, bool available)
		{
			Level = level;
			Current = current;
			Next = next;
			Price = price;
			Available = available;
		}
	}

	public static class UpgradeRules
	{
		public const int MaxLevel = 2;
		public const int HandlingTicks = 3;
		internal const int DryPalletsPerLevel = 4;
		internal const int ColdPalletsPerLevel = 3;
		internal const int TruckPalletsPerLevel = 2;
		internal const int SpeedPerLevel = 15;
		internal const int SavingsPerLevel = 10;

		public static int TruckCapacity(TruckSnapshot truck) =>
			Region.TruckTypes[truck.type].Capacity + truck.upgrades.capacity * TruckPalletsPerLevel;

		/// <summary>Traded pallets on board. Contract loads are not included.</summary>
		public static int TradedPallets(TruckSnapshot truck)
		{
			int pallets = 0;
			foreach (CargoSnapshot lot in truck.cargo)
				pallets += lot.pallets;

			return pallets;
		}

		internal static int SpeedPercent(int type, int level) => Region.TruckTypes[type].Speed * (100 + level * SpeedPerLevel) / 100;
		internal static int RoadCostPercent(int type, int level) => Region.TruckTypes[type].RoadCost * (100 - level * SavingsPerLevel) / 100;

		/// <summary>A trip keeps the speed of its departure. Trips from older saves carry no speed and ran at the van speed.</summary>
		internal static int TripSpeed(TruckSnapshot truck)
		{
			if (!truck.Driving)
				return SpeedPercent(truck.type, truck.upgrades.speed);

			return truck.tripSpeed > 0 ? truck.tripSpeed : SpeedPercent(0, truck.upgrades.speed);
		}
		internal static int HandlingTime(int level) => HandlingTicks - level;

		internal static Route RouteFor(TruckSnapshot truck, int origin, int destination) =>
			Region.FindRoute(origin, destination, TripSpeed(truck), RoadCostPercent(truck.type, truck.upgrades.economy));

		internal static DepotLevels DepotLevelsAt(CompanySnapshot save, int town) =>
			town == DispatchSession.Ridge ? save.ridgeUpgrades : save.alderUpgrades;

		internal static int DepotCapacity(int town, CargoClass cargo, DepotLevels levels)
		{
			return cargo == CargoClass.Chilled
				? (town == DispatchSession.Ridge ? 6 : 8) + levels.cold * ColdPalletsPerLevel
				: (town == DispatchSession.Ridge ? 12 : 16) + levels.dry * DryPalletsPerLevel;
		}

		internal static bool ValidDepotLevels(CompanySnapshot save)
		{
			DepotLevels home = save.alderUpgrades;
			DepotLevels ridge = save.ridgeUpgrades;
			return ValidLevel(home.dry) && ValidLevel(home.cold) && ValidLevel(home.handling) &&
			       ValidLevel(ridge.dry) && ValidLevel(ridge.cold) && ValidLevel(ridge.handling) &&
			       (home.cold == 0 || save.homeColdStorage) && (ridge.cold == 0 || IsColdOpen(DispatchSession.Ridge, save)) &&
			       ((ridge.dry == 0 && ridge.handling == 0) || save.ridgeDepot);
		}

		internal static bool ValidTruckLevels(TruckLevels levels) =>
			ValidLevel(levels.capacity) && ValidLevel(levels.speed) && ValidLevel(levels.economy);

		private static bool ValidLevel(int level) => level >= 0 && level <= MaxLevel;

		internal static bool IsOpenDepot(int town, bool ridgeOpen) => town == Region.Home || (town == DispatchSession.Ridge && ridgeOpen);

		internal static bool IsColdOpen(int town, CompanySnapshot save)
		{
			return town == Region.Home ? save.homeColdStorage : town == DispatchSession.Ridge && save.ridgeDepot && save.ridgeColdStorage;
		}
	}
}
