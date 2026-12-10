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

	public sealed partial class DispatchSession
	{
		public const int MaxUpgradeLevel = 2;
		private const int DryPalletsPerLevel = 4;
		private const int ColdPalletsPerLevel = 3;
		private const int TruckPalletsPerLevel = 2;
		private const int SpeedPerLevel = 15;
		private const int SavingsPerLevel = 10;

		public UpgradeOffer DepotOffer(int town, DepotUpgrade kind)
		{
			DepotLevels levels = DepotLevelsAt(_state, town);
			bool open = HasDepot(town);
			bool available = open && (kind != DepotUpgrade.ColdStorage || HasColdStorage(town));
			int dry = StorageCapacity(town, CargoClass.Dry);
			int cold = StorageCapacity(town, CargoClass.Chilled);
			int handling = HandlingTime(levels.handling);
			return kind switch
			{
				DepotUpgrade.DryStorage => Offer(levels.dry, dry, dry + DryPalletsPerLevel, 140, available),
				DepotUpgrade.ColdStorage => Offer(levels.cold, cold, cold + ColdPalletsPerLevel, 170, available),
				DepotUpgrade.Handling => Offer(levels.handling, handling, handling - 1, 180, available),
				_ => throw new ArgumentOutOfRangeException(nameof(kind))
			};
		}

		public UpgradeOffer TruckOffer(int index, TruckUpgrade kind)
		{
			TruckSnapshot truck = _state.trucks[index];
			int capacity = TruckCapacity(truck);
			int speed = SpeedPercent(truck.upgrades.speed);
			int economy = RoadCostPercent(truck.upgrades.economy);
			bool parked = !truck.Driving;
			return kind switch
			{
				TruckUpgrade.Capacity => Offer(truck.upgrades.capacity, capacity, capacity + TruckPalletsPerLevel, 140, parked),
				TruckUpgrade.Speed => Offer(truck.upgrades.speed, speed, speed + SpeedPerLevel, 150, parked),
				TruckUpgrade.Economy => Offer(truck.upgrades.economy, economy, economy - SavingsPerLevel, 130, parked),
				_ => throw new ArgumentOutOfRangeException(nameof(kind))
			};
		}

		public bool UpgradeDepot(int town, DepotUpgrade kind)
		{
			UpgradeOffer offer = DepotOffer(town, kind);
			if (!offer.Available)
				return false;

			DepotLevels levels = DepotLevelsAt(_state, town);
			switch (kind)
			{
				case DepotUpgrade.DryStorage: levels.dry++; break;
				case DepotUpgrade.ColdStorage: levels.cold++; break;
				case DepotUpgrade.Handling: levels.handling++; break;
			}

			if (town == Ridge)
				_state.ridgeUpgrades = levels;
			else
				_state.alderUpgrades = levels;

			_state.cash -= offer.Price;
			return true;
		}

		public bool UpgradeTruck(int index, TruckUpgrade kind)
		{
			UpgradeOffer offer = TruckOffer(index, kind);
			if (!offer.Available)
				return false;

			TruckSnapshot truck = _state.trucks[index];
			switch (kind)
			{
				case TruckUpgrade.Capacity: truck.upgrades.capacity++; break;
				case TruckUpgrade.Speed: truck.upgrades.speed++; break;
				case TruckUpgrade.Economy: truck.upgrades.economy++; break;
			}

			_state.cash -= offer.Price;
			return true;
		}

		public static int TruckCapacity(TruckSnapshot truck) =>
			Region.TruckTypes[truck.type].Capacity + truck.upgrades.capacity * TruckPalletsPerLevel;

		private UpgradeOffer Offer(int level, int current, int next, int basePrice, bool eligible)
		{
			int price = basePrice * (level + 1);
			return new UpgradeOffer(level, current, next, price, eligible && level < MaxUpgradeLevel && Cash >= price);
		}

		private static int SpeedPercent(int level) => 100 + level * SpeedPerLevel;
		private static int RoadCostPercent(int level) => 100 - level * SavingsPerLevel;
		private static int HandlingTime(int level) => HandlingTicks - level;

		private static Route RouteFor(TruckSnapshot truck, int origin, int destination) =>
			Region.FindRoute(origin, destination, SpeedPercent(truck.upgrades.speed), RoadCostPercent(truck.upgrades.economy));

		private static DepotLevels DepotLevelsAt(CompanySnapshot save, int town) =>
			town == Ridge ? save.ridgeUpgrades : save.alderUpgrades;

		private static int DepotCapacity(int town, CargoClass cargo, DepotLevels levels)
		{
			return cargo == CargoClass.Chilled
				? (town == Ridge ? 6 : 8) + levels.cold * ColdPalletsPerLevel
				: (town == Ridge ? 12 : 16) + levels.dry * DryPalletsPerLevel;
		}

		private static bool ValidDepotLevels(CompanySnapshot save)
		{
			DepotLevels home = save.alderUpgrades;
			DepotLevels ridge = save.ridgeUpgrades;
			return ValidLevel(home.dry) && ValidLevel(home.cold) && ValidLevel(home.handling) &&
			       ValidLevel(ridge.dry) && ValidLevel(ridge.cold) && ValidLevel(ridge.handling) &&
			       (home.cold == 0 || save.homeColdStorage) && (ridge.cold == 0 || IsColdOpen(Ridge, save)) &&
			       ((ridge.dry == 0 && ridge.handling == 0) || save.ridgeDepot);
		}

		private static bool ValidTruckLevels(TruckLevels levels) =>
			ValidLevel(levels.capacity) && ValidLevel(levels.speed) && ValidLevel(levels.economy);

		private static bool ValidLevel(int level) => level >= 0 && level <= MaxUpgradeLevel;
	}
}
