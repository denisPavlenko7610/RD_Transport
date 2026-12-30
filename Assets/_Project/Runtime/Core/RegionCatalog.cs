using System;
using System.Collections.Generic;
using System.Linq;

namespace RDTransport.Core
{
	public sealed class RegionCatalog
	{
		public string Id { get; }
		public IReadOnlyList<Town> Towns { get; }
		public IReadOnlyList<Road> Roads { get; }
		public IReadOnlyList<TruckType> Trucks { get; }
		public IReadOnlyList<Contract> Contracts { get; }

		private RegionCatalog(string id, Town[] towns, Road[] roads, TruckType[] trucks, Contract[] contracts)
		{
			Id = id;
			Towns = Array.AsReadOnly(towns);
			Roads = Array.AsReadOnly(roads);
			Trucks = Array.AsReadOnly(trucks);
			Contracts = Array.AsReadOnly(contracts);
		}

		// Explicit legacy indices are the map from numbered saves to the authored string IDs.
		// Reordering entries in the asset does not change the identity of an existing save.
		public static RegionCatalog Create(Document document)
		{
			if (document == null || string.IsNullOrWhiteSpace(document.territoryId))
				throw new ArgumentException("The catalog needs a territory ID.");

			TownEntry[] towns = SortLegacy(document.towns, "town");
			TruckEntry[] trucks = SortLegacy(document.trucks, "vehicle");
			ContractEntry[] contracts = SortLegacy(document.contracts, "contract");
			ValidateIds(document.roads, "road");

			Dictionary<string, int> townIds = towns.ToDictionary(town => town.id, town => town.legacyId, StringComparer.Ordinal);
			Town[] mappedTowns = towns.Select(town => new Town(town.legacyId, town.name, town.x, town.y, town.id)).ToArray();
			Road[] mappedRoads = document.roads.Select(road =>
				new Road(TownIndex(townIds, road.fromTown), TownIndex(townIds, road.toTown), road.ticks, road.cost, road.id)).ToArray();
			TruckType[] mappedTrucks = trucks.Select(truck =>
				new TruckType(truck.name, truck.capacity, truck.price, truck.refrigerated, truck.tripPremium, truck.speed, truck.roadCost, truck.id)).ToArray();
			Contract[] mappedContracts = contracts.Select(contract =>
				new Contract(contract.legacyId, TownIndex(townIds, contract.origin), TownIndex(townIds, contract.destination),
					contract.cargo, contract.volume, contract.payout, contract.deadline, contract.chilled ? CargoClass.Chilled : CargoClass.Dry, contract.id)).ToArray();

			ValidateRoads(mappedRoads, mappedTowns.Length);
			if (mappedTrucks.Any(truck => truck.Capacity <= 0 || truck.Price < 0 || truck.Speed <= 0 || truck.RoadCost <= 0 || truck.TripPremium < 0) ||
			    mappedContracts.Any(contract => contract.Origin == contract.Destination || contract.Volume <= 0 || contract.Payout <= 0 || contract.Deadline <= 0))
				throw new ArgumentException("The catalog contains an invalid truck or contract.");

			return new RegionCatalog(document.territoryId, mappedTowns, mappedRoads, mappedTrucks, mappedContracts);
		}

		private static int TownIndex(Dictionary<string, int> townIds, string id)
		{
			if (id == null || !townIds.TryGetValue(id, out int index))
				throw new ArgumentException($"Unknown town ID: {id}");

			return index;
		}

		private static T[] SortLegacy<T>(T[] entries, string kind) where T : LegacyEntry
		{
			ValidateIds(entries, kind);
			T[] ordered = entries.OrderBy(entry => entry.legacyId).ToArray();
			for (int index = 0; index < ordered.Length; index++)
			{
				if (ordered[index].legacyId != index)
					throw new ArgumentException($"Missing or duplicate legacy index {index} in the {kind} catalog.");
			}

			return ordered;
		}

		private static void ValidateIds(IEnumerable<Entry> entries, string kind)
		{
			if (entries == null)
				throw new ArgumentException($"Missing {kind} catalog.");

			HashSet<string> ids = new(StringComparer.Ordinal);
			foreach (Entry entry in entries)
			{
				if (entry == null || string.IsNullOrWhiteSpace(entry.id) || !ids.Add(entry.id))
					throw new ArgumentException($"Empty or duplicate {kind} ID: {entry?.id}");
			}

			if (ids.Count == 0)
				throw new ArgumentException($"Empty {kind} catalog.");
		}

		private static void ValidateRoads(Road[] roads, int townCount)
		{
			List<int>[] neighbors = Enumerable.Range(0, townCount).Select(_ => new List<int>()).ToArray();
			foreach (Road road in roads)
			{
				if (road.From == road.To || road.Ticks <= 0 || road.Cost <= 0 || neighbors[road.From].Contains(road.To))
					throw new ArgumentException($"Invalid or duplicate road: {road.Key}");

				neighbors[road.From].Add(road.To);
				neighbors[road.To].Add(road.From);
			}

			HashSet<int> reached = new() { 0 };
			Queue<int> open = new();
			open.Enqueue(0);
			while (open.TryDequeue(out int town))
			{
				foreach (int neighbor in neighbors[town])
				{
					if (reached.Add(neighbor))
						open.Enqueue(neighbor);
				}
			}

			if (reached.Count != townCount)
				throw new ArgumentException("The road network has unreachable towns.");
		}

		[Serializable]
		public sealed class Document
		{
			public string territoryId;
			public TownEntry[] towns;
			public RoadEntry[] roads;
			public TruckEntry[] trucks;
			public ContractEntry[] contracts;
		}

		[Serializable]
		public abstract class Entry
		{
			public string id;
		}

		[Serializable]
		public abstract class LegacyEntry : Entry
		{
			public int legacyId;
		}

		[Serializable]
		public sealed class TownEntry : LegacyEntry
		{
			public string name;
			public float x;
			public float y;
		}

		[Serializable]
		public sealed class RoadEntry : Entry
		{
			public string fromTown;
			public string toTown;
			public int ticks;
			public int cost;
		}

		[Serializable]
		public sealed class TruckEntry : LegacyEntry
		{
			public string name;
			public int capacity;
			public int price;
			public bool refrigerated;
			public int tripPremium;
			public int speed;
			public int roadCost;
		}

		[Serializable]
		public sealed class ContractEntry : LegacyEntry
		{
			public string origin;
			public string destination;
			public string cargo;
			public int volume;
			public int payout;
			public int deadline;
			public bool chilled;
		}
	}
}
