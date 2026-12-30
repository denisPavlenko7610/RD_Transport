using System;
using System.Collections.Generic;

namespace RDTransport.Core
{
	public sealed record Town(int Id, string Name, float X, float Y);
	public sealed record Road(int From, int To, int Ticks, int Cost);
	public enum CargoClass { Dry, Chilled }
	/// <summary>A truck model. Speed and RoadCost are percentages of the Coastal Van; TripPremium is a fixed cost per trip.</summary>
	public sealed record TruckType(string Name, int Capacity, int Price, bool Refrigerated = false, int TripPremium = 0, int Speed = 100, int RoadCost = 100)
	{
		public bool Supports(CargoClass cargo) => cargo == CargoClass.Dry || Refrigerated;
	}
	public sealed record Contract(int Id, int Origin, int Destination, string Cargo, int Volume, int Payout, int Deadline, CargoClass CargoClass = CargoClass.Dry);
	public sealed record Route(int[] Stops, int Ticks, int Cost)
	{
		public int[] SegmentTicks { get; init; } = Array.Empty<int>();
	}

	public static class Region
	{
		public const int Home = 0;
		public const int BoxTruck = 1;
		public const int Reefer = 2;
		public const int SemiTrailer = 4;
		public const int ReeferSemi = 7;

		public static IReadOnlyList<Town> Towns { get; } = Array.AsReadOnly(new Town[]
		{
			new(0, "Alder Quay", .1719f, .6542f),
			new(1, "North Weir", .2031f, .2417f),
			new(2, "Ridge Junction", .4688f, .4381f),
			new(3, "Foxbridge", .7422f, .2024f),
			new(4, "Slateford", .8438f, .5363f),
			new(5, "Saltmere", .6719f, .7524f)
		});

		public static IReadOnlyList<Road> Roads { get; } = Array.AsReadOnly(new Road[]
		{
			new(0, 1, 12, 80), new(0, 2, 10, 65), new(1, 2, 9, 55),
			new(1, 3, 17, 105), new(2, 3, 11, 70), new(2, 4, 13, 85),
			new(2, 5, 13, 85), new(3, 4, 10, 65), new(4, 5, 9, 55)
		});

		public static IReadOnlyList<TruckType> TruckTypes { get; } = Array.AsReadOnly(new TruckType[]
		{
			new("Coastal Van", 6, 250),
			new("Box Truck", 14, 850, Speed: 90, RoadCost: 115),
			new("Reefer", 12, 560, true, 20, 95),
			new("Electric Truck", 10, 1400, Speed: 105, RoadCost: 50),
			new("Semi Trailer", 26, 3200, Speed: 80, RoadCost: 150),
			new("Express Van", 5, 420, Speed: 170, RoadCost: 90),
			new("Flatbed Truck", 18, 1250, Speed: 80, RoadCost: 105),
			new("Reefer Semi", 22, 2600, true, 45, 80, 140)
		});

		public static IReadOnlyList<Contract> Contracts { get; } = Array.AsReadOnly(new Contract[]
		{
			new(0, 0, 1, "Packaged imports", 4, 300, 45),
			new(1, 1, 0, "Grain sacks", 3, 180, 80),
			new(2, 0, 2, "Workshop tools", 5, 255, 100),
			new(3, 2, 4, "Machine parts", 6, 270, 130),
			new(4, 4, 5, "Ceramics", 5, 215, 160),
			new(5, 5, 0, "Salt pallets", 6, 345, 185),
			new(6, 1, 3, "Bagged oats", 4, 300, 210),
			new(7, 3, 2, "Paper rolls", 5, 235, 240),
			new(8, 2, 1, "Hardware", 4, 200, 270),
			new(9, 0, 4, "Bulk imports", 11, 480, 300),
			new(10, 4, 3, "Glass crates", 10, 350, 330),
			new(11, 3, 5, "Packing stock", 12, 420, 360),
			new(12, 0, 1, "Chilled seafood", 4, 390, 150, CargoClass.Chilled),
			new(13, 1, 0, "Fresh dairy", 4, 345, 210, CargoClass.Chilled),
			new(14, 0, 4, "Chilled produce", 5, 505, 265, CargoClass.Chilled),
			new(15, 4, 0, "Cultured dairy", 5, 490, 320, CargoClass.Chilled)
		});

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
