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

		private readonly Dictionary<(int From, int To), Vector2[]> _roads = new();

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
