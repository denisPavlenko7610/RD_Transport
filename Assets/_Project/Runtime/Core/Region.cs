using System;
using System.Collections.Generic;

namespace RDTransport.Core
{
	public sealed record Town(int Id, string Name, float X, float Y, string Key = null);
	public sealed record Road(int From, int To, int Ticks, int Cost, string Key = null);
	public enum CargoClass { Dry, Chilled }
	/// <summary>A truck model. Speed and RoadCost are percentages of the Coastal Van; TripPremium is a fixed cost per trip.</summary>
	public sealed record TruckType(string Name, int Capacity, int Price, bool Refrigerated = false, int TripPremium = 0, int Speed = 100, int RoadCost = 100, string Key = null)
	{
		public bool Supports(CargoClass cargo) => cargo == CargoClass.Dry || Refrigerated;
	}
	public sealed record Contract(int Id, int Origin, int Destination, string Cargo, int Volume, int Payout, int Deadline, CargoClass CargoClass = CargoClass.Dry, string Key = null);
	public sealed record Route(int[] Stops, int Ticks, int Cost)
	{
		public int[] SegmentTicks { get; init; } = Array.Empty<int>();

		/// <summary>This route followed by one that starts where it ends.</summary>
		public Route Then(Route next)
		{
			if (Stops[^1] != next.Stops[0])
				throw new ArgumentException("The next route starts in another town.", nameof(next));

			int[] stops = new int[Stops.Length + next.Stops.Length - 1];
			Stops.CopyTo(stops, 0);
			Array.Copy(next.Stops, 1, stops, Stops.Length, next.Stops.Length - 1);
			int[] segments = new int[SegmentTicks.Length + next.SegmentTicks.Length];
			SegmentTicks.CopyTo(segments, 0);
			next.SegmentTicks.CopyTo(segments, SegmentTicks.Length);
			return new Route(stops, Ticks + next.Ticks, Cost + next.Cost) { SegmentTicks = segments };
		}
	}

	public static class Region
	{
		public const int Home = 0;
		public const int BoxTruck = 1;
		public const int Reefer = 2;
		public const int SemiTrailer = 4;
		public const int ReeferSemi = 7;

		public const string AlderCoast = "alder-coast";

		private static RegionCatalog _catalog;
		private static RegionCatalog Catalog => _catalog ?? throw new InvalidOperationException("The region catalog has not been loaded.");

		public static string Id => Catalog.Id;
		public static IReadOnlyList<Town> Towns => Catalog.Towns;
		public static IReadOnlyList<Road> Roads => Catalog.Roads;
		public static IReadOnlyList<TruckType> TruckTypes => Catalog.Trucks;
		public static IReadOnlyList<Contract> Contracts => Catalog.Contracts;

		public static void Initialize(RegionCatalog catalog)
		{
			if (catalog == null || catalog.Id != AlderCoast)
				throw new ArgumentException("Expected the Alder Coast catalog.", nameof(catalog));

			_catalog = catalog;
		}

		public static Road RoadBetween(int from, int to)
		{
			foreach (Road road in Roads)
			{
				if ((road.From == from && road.To == to) || (road.From == to && road.To == from))
					return road;
			}

			throw new ArgumentException("Towns are not joined by a road.");
		}

		public static Route FindRoute(int origin, int destination) => FindRoute(origin, destination, 100, 100);

		public static Route FindRoute(int origin, int destination, int speedPercent, int roadCostPercent)
		{
			int count = Towns.Count;
			int[] times = new int[count];
			int[] costs = new int[count];
			int[] previous = new int[count];
			bool[] visited = new bool[count];
			Array.Fill(times, int.MaxValue);
			Array.Fill(costs, int.MaxValue);
			Array.Fill(previous, -1);
			times[origin] = 0;
			costs[origin] = 0;

			for (int step = 0; step < count; step++)
			{
				int current = -1;
				for (int town = 0; town < count; town++)
				{
					if (!visited[town] && (current < 0 || IsBetter(times[town], costs[town], times[current], costs[current])))
						current = town;
				}

				if (current < 0 || times[current] == int.MaxValue)
					throw new InvalidOperationException("No route connects the two towns.");

				if (current == destination)
					break;

				visited[current] = true;
				foreach (Road road in Roads)
				{
					int next = road.From == current ? road.To : road.To == current ? road.From : -1;
					if (next < 0 || visited[next])
						continue;

					int time = times[current] + RoundUp(road.Ticks * 100, speedPercent);
					int cost = costs[current] + RoundUp(road.Cost * roadCostPercent, 100);
					if (!IsBetter(time, cost, times[next], costs[next]))
						continue;

					times[next] = time;
					costs[next] = cost;
					previous[next] = current;
				}
			}

			List<int> stops = new();
			for (int stop = destination; stop != -1; stop = previous[stop])
				stops.Add(stop);

			stops.Reverse();
			int[] segments = new int[stops.Count - 1];
			for (int index = 0; index < segments.Length; index++)
				segments[index] = times[stops[index + 1]] - times[stops[index]];

			return new Route(stops.ToArray(), times[destination], costs[destination]) { SegmentTicks = segments };
		}

		private static int RoundUp(int value, int divisor) => (value + divisor - 1) / divisor;

		private static bool IsBetter(int time, int cost, int otherTime, int otherCost)
		{
			return time < otherTime || (time == otherTime && cost < otherCost);
		}
	}
}
