using System;
using System.Collections.Generic;
using RDTransport.Core;
using UnityEngine;

namespace RDTransport.UI
{
	/// <summary>Road center lines of a territory, as map fractions. They are exported together with the map picture.</summary>
	internal sealed class RoadMap
	{
		/// <summary>Height of the map in the plane of the ground: a 45° view shortens distances going up the screen.</summary>
		private const float GroundTilt = .7071f;
		private const float WorldWidth = 128f;
		private const float TurnShare = .045f;
		private const float RoundaboutRadius = 4f;

		private readonly Dictionary<(int From, int To), Vector2[]> _roads = new();
		private readonly Dictionary<(int From, int To), float> _lengths = new();

		internal static RoadMap Load(string territory)
		{
			TextAsset asset = Resources.Load<TextAsset>("Maps/" + territory);
			if (asset == null)
				throw new InvalidOperationException($"The road data for {territory} is missing.");

			RoadMap map = new();
			foreach (RoadData road in JsonUtility.FromJson<MapData>(asset.text).roads)
			{
				Vector2[] points = new Vector2[road.points.Length / 2];
				for (int index = 0; index < points.Length; index++)
					points[index] = new Vector2(road.points[index * 2], road.points[index * 2 + 1]);

				map._roads[(road.from, road.to)] = points;
			}

			foreach (Road road in Region.Roads)
			{
				if (!map._roads.ContainsKey((road.From, road.To)))
					throw new InvalidOperationException($"The map of {territory} has no road {road.From}-{road.To}.");
			}

			return map;
		}

		/// <summary>Position after a share of the road, and the heading on the ground in clockwise degrees from the right.</summary>
		internal (Vector2 Place, float Heading) At(int from, int to, float progress)
		{
			bool forward = _roads.TryGetValue((from, to), out Vector2[] points);
			if (!forward)
				points = _roads[(to, from)];

			float position = Mathf.Clamp01(forward ? progress : 1f - progress) * (points.Length - 1);
			int index = Mathf.Min((int)position, points.Length - 2);
			Vector2 step = (points[index + 1] - points[index]) * (forward ? 1f : -1f);
			float heading = Mathf.Atan2(step.y / (MapViewport.Aspect * GroundTilt), step.x) * Mathf.Rad2Deg;
			return (Vector2.Lerp(points[index], points[index + 1], position - index), heading);
		}

		internal (Vector2 Place, float Heading, int From, int To, float Progress, bool Turning) Follow(Route route, float elapsed)
		{
			if (route.Stops.Length == 1)
			{
				Town town = Region.Towns[route.Stops[0]];
				return (new Vector2(town.X, town.Y), 0f, town.Id, town.Id, 0f, false);
			}

			float segmentStart = 0f;
			int lastSegment = route.SegmentTicks.Length - 1;
			for (int segment = 0; segment <= lastSegment; segment++)
			{
				int duration = route.SegmentTicks[segment];
				float segmentEnd = segmentStart + duration;
				if (segment < lastSegment)
				{
					float turnStart = segmentEnd - duration * TurnShare;
					float turnEnd = segmentEnd + route.SegmentTicks[segment + 1] * TurnShare;
					if (elapsed >= turnStart && elapsed <= turnEnd)
						return Turn(route.Stops[segment], route.Stops[segment + 1], route.Stops[segment + 2], turnStart, turnEnd, elapsed);
				}

				int from = route.Stops[segment];
				int to = route.Stops[segment + 1];
				if (elapsed <= segmentEnd || segment == lastSegment)
				{
					float progress = Mathf.Clamp01((elapsed - segmentStart) / duration);
					(Vector2 place, float heading) = At(from, to, progress);
					return (place, heading, from, to, progress, false);
				}

				segmentStart = segmentEnd;
			}

			return default;
		}

		internal float Length(int from, int to)
		{
			if (_lengths.TryGetValue((from, to), out float length))
				return length;

			bool forward = _roads.TryGetValue((from, to), out Vector2[] points);
			if (!forward)
				points = _roads[(to, from)];

			for (int index = 0; index < points.Length - 1; index++)
			{
				Vector2 step = points[index + 1] - points[index];
				float x = step.x * WorldWidth;
				float y = step.y * WorldWidth / (MapViewport.Aspect * GroundTilt);
				length += Mathf.Sqrt(x * x + y * y);
			}

			_lengths[(from, to)] = length;
			return length;
		}

		private (Vector2 Place, float Heading, int From, int To, float Progress, bool Turning) Turn(
			int from, int townId, int to, float turnStart, float turnEnd, float elapsed)
		{
			(Vector2 approach, float incoming) = At(from, townId, 1f - TurnShare);
			(Vector2 departure, float outgoing) = At(townId, to, TurnShare);
			float turn = Mathf.DeltaAngle(incoming, outgoing);
			float middle = (incoming + turn * .5f) * Mathf.Deg2Rad;
			Vector2 side = new(-Mathf.Sin(middle), Mathf.Cos(middle) * MapViewport.Aspect * GroundTilt);
			Town town = Region.Towns[townId];
			Vector2 center = new(town.X, town.Y);
			Vector2 apex = center + side * (Mathf.Sign(turn) * RoundaboutRadius / WorldWidth);
			float progress = Mathf.Clamp01((elapsed - turnStart) / (turnEnd - turnStart));
			float remaining = 1f - progress;
			Vector2 place = approach * (remaining * remaining) + apex * (2f * remaining * progress) + departure * (progress * progress);
			float heading = Mathf.LerpAngle(incoming, outgoing, Mathf.SmoothStep(0f, 1f, progress));
			return (place, heading, from, to, progress, true);
		}

		[Serializable]
		private sealed class MapData
		{
			public RoadData[] roads;
		}

		[Serializable]
		private sealed class RoadData
		{
			public int from;
			public int to;
			public float[] points;
		}
	}
}
