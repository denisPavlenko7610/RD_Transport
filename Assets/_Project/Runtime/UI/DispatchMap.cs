using System;
using System.Collections.Generic;
using RDTransport.Application;
using RDTransport.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace RDTransport.UI
{
	/// <summary>
	/// The coastal dispatch chart: a vector sea and coastline, curved roads, route highlights, pixel-art
	/// landmarks and moving vehicles. Terrain repaints only on layout; routes repaint every frame while shown.
	/// </summary>
	internal sealed class DispatchMap : VisualElement
	{
		private static readonly Color SeaDeep = new Color32(64, 140, 168, 255);
		private static readonly Color SeaShallow = new Color32(190, 230, 236, 255);
		private static readonly Color Land = new Color32(243, 236, 210, 255);
		private static readonly Color LandShade = new Color32(214, 201, 160, 255);
		private static readonly Color Coast = new Color32(168, 151, 104, 255);
		private static readonly Color Forest = new Color32(120, 165, 108, 255);
		private static readonly Color RoadEdge = new Color32(176, 156, 108, 255);
		private static readonly Color RoadFill = new Color32(255, 250, 232, 255);
		private static readonly Color RoadDash = new Color32(205, 186, 138, 255);
		private static readonly Color Delivery = new Color32(232, 112, 40, 255);
		private static readonly Color Pickup = new Color32(24, 150, 140, 255);

		private static readonly Vector2[] CoastRaw =
		{
			new(0.16f, -0.02f), new(.15f, .15f), new(.09f, .25f), new(.13f, .36f),
			new(.09f, .51f), new(.16f, .62f), new(.12f, .72f), new(.21f, .79f),
			new(.34f, .77f), new(.43f, .84f), new(.51f, .83f), new(.58f, .95f),
			new(.72f, .97f), new(.87f, .87f), new(1.02f, .91f)
		};

		private static readonly Vector2[] IslandRaw =
		{
			new(.27f, .905f), new(.31f, .875f), new(.365f, .885f), new(.385f, .925f), new(.34f, .96f), new(.285f, .945f)
		};

		private static readonly (float X, float Y, float Radius)[] ForestPatches =
		{
			(.31f, .14f, .075f), (.595f, .12f, .065f), (.40f, .58f, .06f), (.91f, .73f, .07f), (.12f, .50f, .04f)
		};

		private static readonly (float Width, float Alpha)[] ShoreBands =
		{
			(74f, .10f), (54f, .12f), (36f, .15f), (20f, .22f), (9f, .34f)
		};

		private static readonly Vector2[] CoastPath = Smooth(CoastRaw, 7, false);
		private static readonly Vector2[] IslandPath = Smooth(IslandRaw, 7, true);
		private static readonly Vector2[] LandPolygon = BuildLand();

		private readonly DispatchSession _session;
		private readonly Marker[] _towns = new Marker[Region.Towns.Count];
		private readonly VisualElement[] _vehicles = new VisualElement[Region.TruckTypes.Count];
		private readonly (TruckSnapshot Truck, DispatchQuote Trip)[] _active =
			new (TruckSnapshot, DispatchQuote)[Region.TruckTypes.Count];
		private readonly VisualElement _terrain = new();
		private readonly VisualElement _routes = new();
		private readonly List<Vector2> _points = new();
		private DispatchQuote _preview;
		private float _partialTick;

		internal DispatchMap(DispatchSession session, Action<int> selectTown)
		{
			_session = session;
			AddToClassList("map");
			RegisterCallback<GeometryChangedEvent>(_ => DrawVehicles(_partialTick));

			Layer(_terrain, DrawTerrain);
			Layer(_routes, DrawRoutes);
			AddSeaLabel("ALDER SOUND", .035f, .46f);
			AddForest();

			foreach (Town town in Region.Towns)
				_towns[town.Id] = new Marker(town, selectTown, this);

			for (int index = 0; index < _vehicles.Length; index++)
			{
				VisualElement vehicle = new() { pickingMode = PickingMode.Ignore };
				vehicle.AddToClassList("route-vehicle");
				vehicle.style.display = DisplayStyle.None;
				Ui.Div(vehicle, "vehicle-shadow").pickingMode = PickingMode.Ignore;
				vehicle.Add(DispatchArt.Vehicle(index));
				_vehicles[index] = vehicle;
				Add(vehicle);
			}
		}

		internal void ShowRoute(int selected, DispatchQuote quote)
		{
			foreach (Town town in Region.Towns)
			{
				Marker marker = _towns[town.Id];
				marker.Button.EnableInClassList("town-selected", town.Id == selected);
				marker.Button.EnableInClassList("town-depot", _session.HasDepot(town.Id));
				marker.Button.EnableInClassList("town-cold-depot", _session.HasColdStorage(town.Id));
				Ui.Show(marker.DepotIcon, _session.HasDepot(town.Id));
				Ui.Show(marker.ColdIcon, _session.HasColdStorage(town.Id));
			}

			_preview = quote;
			for (int index = 0; index < _vehicles.Length; index++)
			{
				TruckSnapshot truck = index < _session.TruckCount ? _session.Truck(index) : null;
				bool driving = truck != null && truck.Driving;
				_active[index] = driving ? (truck, _session.ActiveTrip(truck)) : default;
				_vehicles[index].style.display = driving ? DisplayStyle.Flex : DisplayStyle.None;
				_vehicles[index].EnableInClassList("cold-vehicle", driving && Region.TruckTypes[truck.type].Refrigerated);
			}

			_routes.MarkDirtyRepaint();
			DrawVehicles(_partialTick);
		}

		/// <summary>Shows how many actionable contracts wait in each town and flags the selected contract's destination.</summary>
		internal void Annotate(IReadOnlyList<int> waiting, int target)
		{
			foreach (Town town in Region.Towns)
			{
				Marker marker = _towns[town.Id];
				int count = waiting[town.Id];
				marker.Badge.text = count.ToString();
				Ui.Show(marker.Badge, count > 0);
				marker.Button.EnableInClassList("town-target", town.Id == target);
				Ui.Show(marker.FlagIcon, town.Id == target);
			}
		}

		internal void DrawVehicles(float partialTick)
		{
			_partialTick = partialTick;
			Rect rect = contentRect;
			for (int index = 0; index < _vehicles.Length; index++)
			{
				(TruckSnapshot truck, DispatchQuote trip) = _active[index];
				if (trip == null)
					continue;

				float elapsed = _session.Tick - truck.departure + partialTick;
				(Vector2 position, bool faceLeft) = elapsed < trip.Pickup.Ticks
					? RoutePosition(rect, trip.Pickup, elapsed)
					: RoutePosition(rect, trip.Delivery, elapsed - trip.Pickup.Ticks);
				VisualElement vehicle = _vehicles[index];
				vehicle.style.left = position.x;
				vehicle.style.top = position.y;
				vehicle.EnableInClassList("vehicle-face-left", faceLeft);
			}

			if (_preview != null)
				_routes.MarkDirtyRepaint();
		}

		private void Layer(VisualElement layer, Action<MeshGenerationContext> draw)
		{
			layer.AddToClassList("map-layer");
			layer.pickingMode = PickingMode.Ignore;
			layer.generateVisualContent += draw;
			Add(layer);
		}

		private void AddSeaLabel(string text, float x, float y)
		{
			Label label = new(text) { pickingMode = PickingMode.Ignore };
			label.AddToClassList("lbl");
			label.AddToClassList("sea-label");
			label.style.left = Length.Percent(x * 100);
			label.style.top = Length.Percent(y * 100);
			Add(label);
		}

		private void AddForest()
		{
			(string Style, float X, float Y)[] trees =
			{
				("pine", .285f, .105f), ("poplar", .335f, .16f), ("pine", .31f, .20f),
				("tree-gold", .575f, .09f), ("pine", .615f, .135f), ("tree-green", .60f, .18f),
				("pine", .375f, .55f), ("tree-green", .425f, .60f), ("tree-gold", .39f, .64f),
				("tree-green", .89f, .70f), ("poplar", .935f, .76f), ("pine", .90f, .79f),
				("pine", .115f, .49f), ("tree-green", .15f, .46f),
				("tree-green", .315f, .905f), ("pine", .345f, .93f)
			};

			foreach ((string style, float x, float y) in trees)
			{
				VisualElement tree = DispatchArt.Tile(style);
				tree.AddToClassList("map-tree");
				tree.style.left = Length.Percent(x * 100);
				tree.style.top = Length.Percent(y * 100);
				Add(tree);
			}
		}

		private void DrawTerrain(MeshGenerationContext context)
		{
			Rect rect = context.visualElement.contentRect;
			if (rect.width <= 1 || rect.height <= 1)
				return;

			Painter2D paint = context.painter2D;
			float scale = Mathf.Clamp(Mathf.Min(rect.width, rect.height) / 520f, .6f, 1.7f);
			paint.lineJoin = LineJoin.Round;
			paint.lineCap = LineCap.Round;

			Rectangle(paint, rect, SeaDeep);
			Shore(paint, rect, CoastPath, false, scale);
			Shore(paint, rect, IslandPath, true, scale * .6f);

			Polygon(paint, rect, LandPolygon, Land);
			Polygon(paint, rect, IslandPath, Land);

			float unit = Mathf.Min(rect.width, rect.height) * 1.3f;
			paint.fillColor = new Color(Forest.r, Forest.g, Forest.b, .13f);
			foreach ((float x, float y, float radius) in ForestPatches)
			{
				// Three overlapping discs read as an organic canopy rather than one perfect circle.
				Vector2 centre = new(x * rect.width, y * rect.height);
				Blob(paint, centre, radius * unit);
				Blob(paint, centre + new Vector2(-.45f, .12f) * radius * unit, radius * unit * .72f);
				Blob(paint, centre + new Vector2(.5f, -.2f) * radius * unit, radius * unit * .66f);
			}

			Stipple(paint, rect, scale);
			Graticule(paint, rect);

			Trace(paint, rect, CoastPath, false);
			paint.strokeColor = new Color(LandShade.r, LandShade.g, LandShade.b, .8f);
			paint.lineWidth = 7f * scale;
			paint.Stroke();
			Trace(paint, rect, CoastPath, false);
			paint.strokeColor = Coast;
			paint.lineWidth = 1.6f * scale;
			paint.Stroke();
			Trace(paint, rect, IslandPath, true);
			paint.strokeColor = Coast;
			paint.lineWidth = 1.4f * scale;
			paint.Stroke();

			Waves(paint, rect, scale);
			foreach (Road road in Region.Roads)
				DrawRoad(paint, rect, road, scale);

			Compass(paint, new Vector2(rect.width * .09f, rect.height * .87f), 27f * scale);
			Vignette(paint, rect, scale);
		}

		/// <summary>Darkens the edges in soft steps so the chart reads as a lit table.</summary>
		private static void Vignette(Painter2D paint, Rect rect, float scale)
		{
			const int Steps = 12;
			float band = 5f * scale;
			for (int step = 0; step < Steps; step++)
			{
				float inset = band * (step + .5f);
				paint.BeginPath();
				paint.MoveTo(new Vector2(inset, inset));
				paint.LineTo(new Vector2(rect.width - inset, inset));
				paint.LineTo(new Vector2(rect.width - inset, rect.height - inset));
				paint.LineTo(new Vector2(inset, rect.height - inset));
				paint.ClosePath();
				paint.strokeColor = new Color(.02f, .10f, .16f, .15f * (Steps - step) / Steps * (Steps - step) / Steps);
				paint.lineWidth = band + .5f;
				paint.Stroke();
			}
		}

		private void DrawRoute(Painter2D paint, Rect rect, Route route, Color color, float scale)
		{
			_points.Clear();
			for (int index = 1; index < route.Stops.Length; index++)
				Sample(_points, rect, route.Stops[index - 1], route.Stops[index], index > 1);

			if (_points.Count < 2)
				return;

			Stroke(paint, _points, new Color(color.r, color.g, color.b, .24f), 13f * scale);
			Stroke(paint, _points, color, 5.5f * scale);
			float phase = Time.realtimeSinceStartup * 26f * scale;
			Dashed(paint, _points, 6f * scale, 10f * scale, phase, new Color(1, 1, 1, .92f), 2.2f * scale);

			Endpoint(paint, _points[0], color, scale);
			Endpoint(paint, _points[_points.Count - 1], color, scale);
		}

		private static void Blob(Painter2D paint, Vector2 centre, float radius)
		{
			paint.BeginPath();
			paint.Arc(centre, radius, Angle.Degrees(0), Angle.Degrees(360));
			paint.ClosePath();
			paint.Fill();
		}

		private static void Endpoint(Painter2D paint, Vector2 at, Color color, float scale)
		{
			paint.BeginPath();
			paint.Arc(at, 6.5f * scale, Angle.Degrees(0), Angle.Degrees(360));
			paint.ClosePath();
			paint.fillColor = Color.white;
			paint.Fill();
			paint.strokeColor = color;
			paint.lineWidth = 3f * scale;
			paint.Stroke();
		}

		private void DrawRoutes(MeshGenerationContext context)
		{
			Rect rect = context.visualElement.contentRect;
			if (_preview == null || rect.width <= 1 || rect.height <= 1)
				return;

			Painter2D paint = context.painter2D;
			float scale = Mathf.Clamp(Mathf.Min(rect.width, rect.height) / 520f, .6f, 1.7f);
			paint.lineJoin = LineJoin.Round;
			paint.lineCap = LineCap.Round;
			DrawRoute(paint, rect, _preview.Pickup, Pickup, scale);
			DrawRoute(paint, rect, _preview.Delivery, Delivery, scale);
		}

		private static void DrawRoad(Painter2D paint, Rect rect, Road road, float scale)
		{
			List<Vector2> points = new(32);
			Sample(points, rect, road.From, road.To, false);
			Stroke(paint, points, RoadEdge, 8.5f * scale);
			Stroke(paint, points, RoadFill, 5.5f * scale);
			Dashed(paint, points, 6f * scale, 7f * scale, 0, RoadDash, 1.3f * scale);
		}

		private static void Shore(Painter2D paint, Rect rect, Vector2[] path, bool closed, float scale)
		{
			foreach ((float width, float alpha) in ShoreBands)
			{
				Trace(paint, rect, path, closed);
				paint.strokeColor = new Color(SeaShallow.r, SeaShallow.g, SeaShallow.b, alpha);
				paint.lineWidth = width * scale;
				paint.Stroke();
			}
		}

		private static void Graticule(Painter2D paint, Rect rect)
		{
			paint.strokeColor = new Color(1, 1, 1, .12f);
			paint.lineWidth = 1f;
			paint.BeginPath();
			for (int step = 1; step < 8; step++)
			{
				paint.MoveTo(new Vector2(rect.width * step / 8f, 0));
				paint.LineTo(new Vector2(rect.width * step / 8f, rect.height));
			}

			for (int step = 1; step < 6; step++)
			{
				paint.MoveTo(new Vector2(0, rect.height * step / 6f));
				paint.LineTo(new Vector2(rect.width, rect.height * step / 6f));
			}

			paint.Stroke();
		}

		private static void Stipple(Painter2D paint, Rect rect, float scale)
		{
			uint seed = 7919;
			paint.fillColor = new Color(LandShade.r, LandShade.g, LandShade.b, .55f);
			float size = 1.7f * scale;
			for (int attempt = 0; attempt < 260; attempt++)
			{
				Vector2 point = new(Next(ref seed), Next(ref seed));
				if (!Inside(LandPolygon, point))
					continue;

				Vector2 at = new(point.x * rect.width, point.y * rect.height);
				paint.BeginPath();
				paint.MoveTo(at);
				paint.LineTo(at + new Vector2(size, 0));
				paint.LineTo(at + new Vector2(size, size));
				paint.LineTo(at + new Vector2(0, size));
				paint.ClosePath();
				paint.Fill();
			}
		}

		private static void Waves(Painter2D paint, Rect rect, float scale)
		{
			uint seed = 104729;
			paint.strokeColor = new Color(1, 1, 1, .26f);
			paint.lineWidth = 1.6f * scale;
			paint.BeginPath();
			for (int attempt = 0; attempt < 90; attempt++)
			{
				Vector2 point = new(Next(ref seed), Next(ref seed));
				Vector2 probe = point + new Vector2(.02f, 0);
				if (Inside(LandPolygon, point) || Inside(LandPolygon, probe) || Inside(IslandPath, point) || Inside(IslandPath, probe))
					continue;

				Vector2 at = new(point.x * rect.width, point.y * rect.height);
				paint.MoveTo(at);
				paint.QuadraticCurveTo(at + new Vector2(6, -5) * scale, at + new Vector2(12, 0) * scale);
				paint.QuadraticCurveTo(at + new Vector2(18, 5) * scale, at + new Vector2(24, 0) * scale);
			}

			paint.Stroke();
		}

		private static void Compass(Painter2D paint, Vector2 center, float radius)
		{
			Color ink = new(1, 1, 1, .85f);
			paint.BeginPath();
			paint.Arc(center, radius, Angle.Degrees(0), Angle.Degrees(360));
			paint.ClosePath();
			paint.strokeColor = new Color(1, 1, 1, .55f);
			paint.lineWidth = 1.4f;
			paint.Stroke();
			paint.BeginPath();
			paint.Arc(center, radius * .62f, Angle.Degrees(0), Angle.Degrees(360));
			paint.ClosePath();
			paint.strokeColor = new Color(1, 1, 1, .3f);
			paint.Stroke();

			for (int arm = 0; arm < 4; arm++)
			{
				float angle = arm * Mathf.PI * .5f - Mathf.PI * .5f;
				Vector2 axis = new(Mathf.Cos(angle), Mathf.Sin(angle));
				Vector2 side = new(-axis.y, axis.x);
				paint.BeginPath();
				paint.MoveTo(center + axis * radius * 1.3f);
				paint.LineTo(center + side * radius * .2f);
				paint.LineTo(center - side * radius * .2f);
				paint.ClosePath();
				paint.fillColor = arm == 0 ? ink : new Color(1, 1, 1, .5f);
				paint.Fill();
			}
		}

		private (Vector2 Position, bool FaceLeft) RoutePosition(Rect rect, Route route, float elapsed)
		{
			for (int index = 1; index < route.Stops.Length; index++)
			{
				int from = route.Stops[index - 1];
				int to = route.Stops[index];
				int duration = route.SegmentTicks[index - 1];
				if (elapsed <= duration || index == route.Stops.Length - 1)
				{
					float progress = Mathf.Clamp01(elapsed / duration);
					Vector2 position = RoadAt(rect, from, to, progress);
					Vector2 ahead = RoadAt(rect, from, to, Mathf.Min(1f, progress + .02f));
					return (position, ahead.x < position.x);
				}

				elapsed -= duration;
			}

			return (Pixel(rect, route.Stops[0]), false);
		}

		private static void Sample(List<Vector2> points, Rect rect, int from, int to, bool skipFirst)
		{
			const int Steps = 28;
			for (int step = skipFirst ? 1 : 0; step <= Steps; step++)
				points.Add(RoadAt(rect, from, to, step / (float)Steps));
		}

		private static Vector2 RoadAt(Rect rect, int from, int to, float t)
		{
			Road road = Region.RoadBetween(from, to);
			Vector2 a = Pixel(rect, road.From);
			Vector2 b = Pixel(rect, road.To);
			Vector2 control = Control(a, b, road);
			float u = from == road.From ? t : 1f - t;
			float v = 1f - u;
			return v * v * a + 2f * v * u * control + u * u * b;
		}

		private static Vector2 Control(Vector2 a, Vector2 b, Road road)
		{
			Vector2 direction = b - a;
			float length = direction.magnitude;
			Vector2 normal = length > 0 ? new Vector2(-direction.y, direction.x) / length : Vector2.zero;
			float bend = ((road.From + road.To) % 2 == 0 ? 1f : -1f) * (.07f + .025f * ((road.From + 2 * road.To) % 3));
			return (a + b) * .5f + normal * length * bend;
		}

		private static Vector2 Pixel(Rect rect, int town) =>
			new(Region.Towns[town].X * rect.width, Region.Towns[town].Y * rect.height);

		private static void Rectangle(Painter2D paint, Rect rect, Color color)
		{
			paint.BeginPath();
			paint.MoveTo(Vector2.zero);
			paint.LineTo(new Vector2(rect.width, 0));
			paint.LineTo(new Vector2(rect.width, rect.height));
			paint.LineTo(new Vector2(0, rect.height));
			paint.ClosePath();
			paint.fillColor = color;
			paint.Fill();
		}

		private static void Polygon(Painter2D paint, Rect rect, Vector2[] points, Color color)
		{
			Trace(paint, rect, points, true);
			paint.fillColor = color;
			paint.Fill();
		}

		private static void Trace(Painter2D paint, Rect rect, Vector2[] points, bool closed)
		{
			paint.BeginPath();
			paint.MoveTo(new Vector2(points[0].x * rect.width, points[0].y * rect.height));
			for (int index = 1; index < points.Length; index++)
				paint.LineTo(new Vector2(points[index].x * rect.width, points[index].y * rect.height));

			if (closed)
				paint.ClosePath();
		}

		private static void Stroke(Painter2D paint, List<Vector2> points, Color color, float width)
		{
			paint.BeginPath();
			paint.MoveTo(points[0]);
			for (int index = 1; index < points.Count; index++)
				paint.LineTo(points[index]);

			paint.strokeColor = color;
			paint.lineWidth = width;
			paint.Stroke();
		}

		private static void Dashed(Painter2D paint, List<Vector2> points, float dash, float gap, float phase, Color color, float width)
		{
			float period = dash + gap;
			float travelled = -phase;
			paint.BeginPath();
			for (int index = 1; index < points.Count; index++)
			{
				Vector2 from = points[index - 1];
				Vector2 to = points[index];
				float length = (to - from).magnitude;
				if (length < .01f)
					continue;

				Vector2 direction = (to - from) / length;
				float position = 0;
				while (position < length)
				{
					float cycle = Mathf.Repeat(travelled + position, period);
					bool drawing = cycle < dash;
					float run = drawing ? dash - cycle : period - cycle;
					float end = Mathf.Min(length, position + Mathf.Max(run, .05f));
					if (drawing)
					{
						paint.MoveTo(from + direction * position);
						paint.LineTo(from + direction * end);
					}

					position = end;
				}

				travelled += length;
			}

			paint.strokeColor = color;
			paint.lineWidth = width;
			paint.Stroke();
		}

		private static Vector2[] Smooth(Vector2[] raw, int steps, bool closed)
		{
			List<Vector2> result = new();
			int count = raw.Length;
			int segments = closed ? count : count - 1;
			for (int index = 0; index < segments; index++)
			{
				Vector2 p0 = raw[closed ? (index - 1 + count) % count : Mathf.Max(index - 1, 0)];
				Vector2 p1 = raw[index];
				Vector2 p2 = raw[(index + 1) % count];
				Vector2 p3 = raw[closed ? (index + 2) % count : Mathf.Min(index + 2, count - 1)];
				for (int step = 0; step < steps; step++)
				{
					float t = step / (float)steps;
					float t2 = t * t;
					float t3 = t2 * t;
					result.Add(.5f * (2f * p1 + (p2 - p0) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (3f * p1 - p0 - 3f * p2 + p3) * t3));
				}
			}

			if (!closed)
				result.Add(raw[count - 1]);

			return result.ToArray();
		}

		private static Vector2[] BuildLand()
		{
			List<Vector2> land = new(CoastPath) { new Vector2(1.02f, -0.02f) };
			return land.ToArray();
		}

		private static bool Inside(Vector2[] polygon, Vector2 point)
		{
			bool inside = false;
			for (int index = 0, previous = polygon.Length - 1; index < polygon.Length; previous = index++)
			{
				Vector2 a = polygon[index];
				Vector2 b = polygon[previous];
				if ((a.y > point.y) != (b.y > point.y) && point.x < (b.x - a.x) * (point.y - a.y) / (b.y - a.y) + a.x)
					inside = !inside;
			}

			return inside;
		}

		private static float Next(ref uint seed)
		{
			seed = seed * 1664525u + 1013904223u;
			return (seed >> 8) / 16777216f;
		}

		private sealed class Marker
		{
			internal readonly Button Button;
			internal readonly Label Badge;
			internal readonly VisualElement DepotIcon;
			internal readonly VisualElement ColdIcon;
			internal readonly VisualElement FlagIcon;

			internal Marker(Town town, Action<int> select, VisualElement parent)
			{
				Button = new Button(() => select(town.Id)) { tooltip = town.Name };
				Button.AddToClassList("btn");
				Button.AddToClassList("town");
				Button.style.left = Length.Percent(town.X * 100);
				Button.style.top = Length.Percent(town.Y * 100);

				VisualElement pin = Ui.Div(Button, "town-pin");
				pin.pickingMode = PickingMode.Ignore;
				Ui.Div(pin, "town-ring").pickingMode = PickingMode.Ignore;
				Ui.Div(pin, "town-shadow").pickingMode = PickingMode.Ignore;
				pin.Add(DispatchArt.Landmark(town.Id));
				Badge = Ui.Text(pin, "", "town-badge");

				VisualElement tag = Ui.Div(Button, "town-tag");
				tag.pickingMode = PickingMode.Ignore;
				FlagIcon = Ui.Icon(tag, "flag", "town-icon town-flag");
				Ui.Text(tag, town.Name, "town-name");
				DepotIcon = Ui.Icon(tag, "warehouse", "town-icon town-depot-icon");
				ColdIcon = Ui.Icon(tag, "snowflake", "town-icon town-cold-icon");
				parent.Add(Button);
			}
		}
	}
}
