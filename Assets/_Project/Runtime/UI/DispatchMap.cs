using System;
using System.Collections.Generic;
using RDTransport.Application;
using RDTransport.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace RDTransport.UI
{
	/// <summary>
	/// The territory map: a rendered picture per day phase, route highlights, moving vehicles, and town tags.
	/// Everything on the ground sits in one element that is panned and scaled; tags keep a constant size above it.
	/// </summary>
	internal sealed class DispatchMap : VisualElement
	{
		private const string Territory = "alder-coast";

		/// <summary>Width of the map in the world units of the art. One unit is about 4 m.</summary>
		private const float WorldWidth = 128f;
		private const float TagDrop = 5.6f;
		private const float TownReach = 6.5f;
		private const float MinTouchReach = 24f;
		private const float LaneOffset = .36f;

		/// <summary>Side of a square vehicle cell in world units. Trucks are drawn larger than the houses to stay readable.</summary>
		private static readonly float[] VehicleSize = { 3.5f, 5.3f, 5.7f, 5.1f, 8.8f, 3.5f, 5.7f, 8.8f };

		private static readonly string[] PhaseClasses = { "map-dawn", "map-day", "map-dusk", "map-night" };
		private static readonly CustomStyleProperty<Color> RouteDeliveryColor = new("--map-delivery");
		private static readonly CustomStyleProperty<Color> RoutePickupColor = new("--map-pickup");
		private static readonly CustomStyleProperty<Color> WhiteColor = new("--map-white");

		private readonly DispatchSession _session;
		private readonly Action<int> _selectTown;
		private readonly RoadMap _roads = RoadMap.Load(Territory);
		private readonly VisualElement _ground = new() { usageHints = UsageHints.GroupTransform };
		private readonly VisualElement[] _phases = new VisualElement[PhaseClasses.Length];
		private readonly VisualElement _routes = new();
		private readonly VisualElement _tags = new();
		private readonly Marker[] _towns = new Marker[Region.Towns.Count];
		private readonly SpriteCell[] _vehicles = new SpriteCell[DispatchSession.MaxFleet];
		private readonly (TruckSnapshot Truck, DispatchQuote Trip)[] _active =
			new (TruckSnapshot, DispatchQuote)[DispatchSession.MaxFleet];
		private readonly (Vector2 Place, float Heading, int From, int To, float Progress, bool Turning)[] _positions =
			new (Vector2, float, int, int, float, bool)[DispatchSession.MaxFleet];
		private readonly List<Vector2> _points = new();
		private readonly List<Rect> _labelObstacles = new();
		private IVisualElementScheduledItem _labelPriorityRefresh;
		private DispatchQuote _preview;
		private int _selected = -1;
		private int _followedTruck = -1;
		private float _partialTick;
		private Color _routeDeliveryColor;
		private Color _routePickupColor;
		private Color _whiteColor;

		internal MapViewport Viewport { get; } = new();
		internal event Action FollowingChanged;

		internal DispatchMap(DispatchSession session, Action<int> selectTown)
		{
			_session = session;
			_selectTown = selectTown;
			AddToClassList("map");
			RegisterCallback<CustomStyleResolvedEvent>(ResolveColors);

			Layer(this, _ground, "map-ground");
			for (int index = 0; index < _phases.Length; index++)
			{
				_phases[index] = new VisualElement();
				Layer(_ground, _phases[index], "map-layer map-phase " + PhaseClasses[index]);
			}

			Layer(_ground, _routes, "map-layer");
			_routes.generateVisualContent += DrawRoutes;

			for (int index = 0; index < _vehicles.Length; index++)
			{
				_vehicles[index] = DispatchArt.Vehicle(0);
				_vehicles[index].AddToClassList("route-vehicle");
				Ui.Show(_vehicles[index], false);
				_ground.Add(_vehicles[index]);
			}

			Layer(this, _tags, "map-layer");
			foreach (Town town in Region.Towns)
				_towns[town.Id] = new Marker(town, selectTown, _tags);

			RegisterCallback<GeometryChangedEvent>(_ => Resize());
			_ = new MapGestures(this, Viewport, Tap, ApplyView, StopFollowing);
		}

		internal void ShowRoute(int selected, DispatchQuote quote)
		{
			_selected = selected;
			foreach (Town town in Region.Towns)
			{
				Marker marker = _towns[town.Id];
				marker.Button.EnableInClassList("town-selected", town.Id == selected);
				Ui.Show(marker.DepotIcon, _session.HasDepot(town.Id));
				Ui.Show(marker.ColdIcon, _session.HasColdStorage(town.Id));
			}

			_preview = quote;
			for (int index = 0; index < _vehicles.Length; index++)
			{
				TruckSnapshot truck = index < _session.TruckCount ? _session.Truck(index) : null;
				bool driving = truck != null && truck.Driving;
				_active[index] = driving ? (truck, _session.ActiveTrip(truck)) : default;
				Ui.Show(_vehicles[index], driving);
				if (!driving)
					continue;

				DispatchArt.SetVehicle(_vehicles[index], truck.type);
				float size = VehicleSize[truck.type] / WorldWidth * 100f;
				_vehicles[index].style.width = Length.Percent(size);
				_vehicles[index].style.height = Length.Percent(size * MapViewport.Aspect);
			}

			if (_followedTruck >= 0 && _active[_followedTruck].Trip == null)
				StopFollowing();

			_routes.MarkDirtyRepaint();
			Draw(_partialTick);
		}

		internal bool IsFollowing(int truck) => _followedTruck == truck;

		internal void Follow(int truck)
		{
			if (truck < 0 || truck >= _active.Length || _active[truck].Trip == null || _followedTruck == truck)
				return;

			_followedTruck = truck;
			Draw(_partialTick);
			FollowingChanged?.Invoke();
		}

		internal void StopFollowing()
		{
			if (_followedTruck < 0)
				return;

			_followedTruck = -1;
			FollowingChanged?.Invoke();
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

			RequestLabelPriorityRefresh();
		}

		/// <summary>Moves the vehicles and the daylight to a moment inside the current game minute.</summary>
		internal void Draw(float partialTick)
		{
			_partialTick = partialTick;
			for (int index = 0; index < _vehicles.Length; index++)
			{
				(TruckSnapshot truck, DispatchQuote trip) = _active[index];
				if (trip == null)
				{
					_positions[index] = default;
					continue;
				}

				float elapsed = _session.Tick - truck.departure + partialTick;
				_positions[index] = elapsed < trip.Pickup.Ticks
					? _roads.Follow(trip.Pickup, elapsed)
					: _roads.Follow(trip.Delivery, elapsed - trip.Pickup.Ticks);
			}

			Vector2 followedPlace = default;
			bool foundFollowedTruck = false;
			for (int index = 0; index < _vehicles.Length; index++)
			{
				(TruckSnapshot truck, DispatchQuote trip) = _active[index];
				if (trip == null)
					continue;

				(Vector2 Place, float Heading, int From, int To, float Progress, bool Turning) movement = _positions[index];
				Vector2 place = movement.Place;
				float heading = movement.Heading;
				if (!movement.Turning)
					(place, heading) = WithTrafficSpacing(index, movement);

				// Traffic keeps to the right-hand lane; opposing traffic uses enough offset to clear the vehicle cells.
				float radians = heading * Mathf.Deg2Rad;
				float laneOffset = LaneOffsetFor(index, movement);
				place += new Vector2(-Mathf.Sin(radians), Mathf.Cos(radians) * MapViewport.Aspect * .7071f) * laneOffset / WorldWidth;
				_vehicles[index].style.left = Length.Percent(place.x * 100f);
				_vehicles[index].style.top = Length.Percent(place.y * 100f);
				DispatchArt.SetHeading(_vehicles[index], heading);
				if (index == _followedTruck)
				{
					followedPlace = place;
				}
			}

			foundFollowedTruck = _followedTruck >= 0 && _active[_followedTruck].Trip != null;

			if (_followedTruck >= 0)
			{
				if (foundFollowedTruck)
				{
					Viewport.LookAt(followedPlace);
					ApplyView();
				}
				else
					StopFollowing();
			}

			DrawLight(partialTick);
			if (_preview != null)
				_routes.MarkDirtyRepaint();

			RequestLabelPriorityRefresh();
		}

		private void DrawLight(float partialTick)
		{
			(DayPhase from, DayPhase to, float blend) = DayClock.LightAt(_session.Tick, partialTick);
			for (int index = 0; index < _phases.Length; index++)
			{
				DayPhase phase = (DayPhase)index;
				bool visible = phase == to || (phase == from && blend < 1f);
				Ui.Show(_phases[index], visible);
				if (!visible)
					continue;

				_phases[index].style.opacity = phase == to && from != to ? blend : 1f;
			}

			// The incoming picture has to lie above the outgoing one. Night comes last, so only dawn needs a swap.
			if (from == DayPhase.Night && to == DayPhase.Dawn)
				_phases[(int)DayPhase.Dawn].PlaceInFront(_phases[(int)DayPhase.Night]);
			else if (_ground.IndexOf(_phases[0]) != 0)
				_phases[0].SendToBack();
		}

		private static void Layer(VisualElement parent, VisualElement layer, string classes)
		{
			Ui.Style(layer, classes);
			layer.pickingMode = PickingMode.Ignore;
			parent.Add(layer);
		}

		private void Resize()
		{
			bool first = Viewport.BaseSize == Vector2.zero;
			Viewport.Resize(contentRect.size);
			if (first)
				Viewport.LookAt(new Vector2(Region.Towns[Region.Home].X, Region.Towns[Region.Home].Y));

			_ground.style.width = Viewport.BaseSize.x;
			_ground.style.height = Viewport.BaseSize.y;
			ApplyView();
		}

		private void ApplyView()
		{
			_ground.style.translate = new Translate(Viewport.Offset.x, Viewport.Offset.y);
			_ground.style.scale = new Scale(new Vector2(Viewport.Zoom, Viewport.Zoom));
			foreach (Town town in Region.Towns)
			{
				float drop = TagDrop / WorldWidth * MapViewport.Aspect;
				Vector2 point = Viewport.PointOf(new Vector2(town.X, town.Y + drop));
				_towns[town.Id].Button.style.left = point.x;
				_towns[town.Id].Button.style.top = point.y;
			}

			RequestLabelPriorityRefresh();
		}

		private void RequestLabelPriorityRefresh()
		{
			if (_labelPriorityRefresh == null)
				_labelPriorityRefresh = schedule.Execute(RefreshLabelPriorities).StartingIn(0);
			else
				_labelPriorityRefresh.ExecuteLater(0);
		}

		private void RefreshLabelPriorities()
		{
			_labelObstacles.Clear();
			foreach (Marker marker in _towns)
			{
				marker.Name.style.visibility = Visibility.Visible;
				marker.Badge.style.visibility = Visibility.Visible;
				marker.Button.RemoveFromClassList("town-quiet");
			}

			if (_selected >= 0 && _selected < _towns.Length)
				AddLabelObstacle(_towns[_selected].Name.worldBound);

			foreach (Marker marker in _towns)
			{
				if (marker.Badge.resolvedStyle.display == DisplayStyle.None || !OnMap(marker.Badge.worldBound))
					continue;

				Rect bounds = marker.Badge.worldBound;
				if (OverlapsLabelObstacle(bounds))
					marker.Badge.style.visibility = Visibility.Hidden;
				else
					_labelObstacles.Add(bounds);
			}

			foreach (SpriteCell vehicle in _vehicles)
			{
				if (vehicle.resolvedStyle.display != DisplayStyle.None && OnMap(vehicle.worldBound))
					_labelObstacles.Add(vehicle.worldBound);
			}

			foreach (Town town in Region.Towns)
			{
				if (town.Id == _selected)
					continue;

				Marker marker = _towns[town.Id];
				Rect bounds = marker.Name.worldBound;
				if (!OnMap(bounds))
					continue;

				if (OverlapsLabelObstacle(bounds))
				{
					marker.Name.style.visibility = Visibility.Hidden;
					marker.Button.AddToClassList("town-quiet");
				}
				else
					_labelObstacles.Add(bounds);
			}
		}

		private bool OnMap(Rect bounds) => worldBound.Overlaps(bounds);

		private bool OverlapsLabelObstacle(Rect bounds)
		{
			foreach (Rect obstacle in _labelObstacles)
			{
				if (bounds.Overlaps(obstacle))
					return true;
			}

			return false;
		}

		private void AddLabelObstacle(Rect bounds)
		{
			if (OnMap(bounds))
				_labelObstacles.Add(bounds);
		}

		private void Tap(Vector2 point)
		{
			int town = TownAt(point);
			if (town >= 0)
				_selectTown(town);
		}

		/// <summary>The town whose tag or built-up area is under the point, or -1.</summary>
		private int TownAt(Vector2 point)
		{
			foreach (Marker marker in _towns)
			{
				if (marker.Button.ContainsPoint(this.ChangeCoordinatesTo(marker.Button, point)))
					return Array.IndexOf(_towns, marker);
			}

			float reach = Mathf.Max(MinTouchReach, TownReach / WorldWidth * Viewport.BaseSize.x * Viewport.Zoom);
			int nearest = -1;
			foreach (Town town in Region.Towns)
			{
				float distance = Vector2.Distance(point, Viewport.PointOf(new Vector2(town.X, town.Y)));
				if (distance > reach)
					continue;

				reach = distance;
				nearest = town.Id;
			}

			return nearest;
		}

		private (Vector2 Place, float Heading) WithTrafficSpacing(
			int truckIndex, (Vector2 Place, float Heading, int From, int To, float Progress, bool Turning) movement)
		{
			float length = _roads.Length(movement.From, movement.To);
			if (length <= 0f)
				return (movement.Place, movement.Heading);

			float progress = movement.Progress;
			float behindStart = 0f;
			for (int index = 0; index < _active.Length; index++)
			{
				if (index == truckIndex || _active[index].Trip == null)
					continue;

				(Vector2 Place, float Heading, int From, int To, float Progress, bool Turning) other = _positions[index];
				bool ahead = other.Progress > movement.Progress ||
				             (Mathf.Approximately(other.Progress, movement.Progress) && index < truckIndex);
				if (other.Turning || other.From != movement.From || other.To != movement.To || !ahead)
					continue;

				float gap = (VehicleSize[_active[truckIndex].Truck.type] + VehicleSize[_active[index].Truck.type]) * .75f + .5f;
				gap = Mathf.Min(gap, (1f - movement.Progress) * length);
				float target = other.Progress - gap / length;
				if (target < 0f)
				{
					progress = 0f;
					behindStart = Mathf.Max(behindStart, -target * length);
				}
				else if (behindStart <= 0f)
					progress = Mathf.Min(progress, target);
			}

			if (behindStart > 0f)
			{
				(Vector2 Place, float Heading) start = _roads.At(movement.From, movement.To, 0f);
				float radians = start.Heading * Mathf.Deg2Rad;
				Vector2 direction = new(Mathf.Cos(radians), Mathf.Sin(radians) * MapViewport.Aspect * .7071f);
				return (start.Place - direction * behindStart / WorldWidth, start.Heading);
			}

			return progress < movement.Progress ? _roads.At(movement.From, movement.To, progress) : (movement.Place, movement.Heading);
		}

		private float LaneOffsetFor(
			int truckIndex, (Vector2 Place, float Heading, int From, int To, float Progress, bool Turning) movement)
		{
			float laneOffset = LaneOffset;
			for (int index = 0; index < _active.Length; index++)
			{
				if (index == truckIndex || _active[index].Trip == null)
					continue;

				(Vector2 Place, float Heading, int From, int To, float Progress, bool Turning) other = _positions[index];
				if (!other.Turning && other.From == movement.To && other.To == movement.From)
					laneOffset = Mathf.Max(laneOffset, VehicleSize[_active[truckIndex].Truck.type] * .8f);
			}

			return laneOffset;
		}

		private void DrawRoutes(MeshGenerationContext context)
		{
			Rect rect = context.visualElement.contentRect;
			if (rect.width <= 1 || rect.height <= 1)
				return;

			Painter2D paint = context.painter2D;
			float unit = rect.width / WorldWidth;
			paint.lineJoin = LineJoin.Round;
			paint.lineCap = LineCap.Round;
			if (_selected >= 0)
				DrawSelection(paint, rect, Region.Towns[_selected], unit);

			if (_preview == null)
				return;

			DrawRoute(paint, rect, _preview.Pickup, _routePickupColor, unit);
			DrawRoute(paint, rect, _preview.Delivery, _routeDeliveryColor, unit);
		}

		private void ResolveColors(CustomStyleResolvedEvent evt)
		{
			if (evt.customStyle.TryGetValue(RouteDeliveryColor, out Color routeDeliveryColor))
				_routeDeliveryColor = routeDeliveryColor;

			if (evt.customStyle.TryGetValue(RoutePickupColor, out Color routePickupColor))
				_routePickupColor = routePickupColor;

			if (evt.customStyle.TryGetValue(WhiteColor, out Color whiteColor))
				_whiteColor = whiteColor;

			_routes.MarkDirtyRepaint();
		}

		private void DrawSelection(Painter2D paint, Rect rect, Town town, float unit)
		{
			const int Steps = 48;
			Vector2 center = new(town.X * rect.width, town.Y * rect.height);
			paint.BeginPath();
			for (int step = 0; step < Steps; step++)
			{
				float angle = step * Mathf.PI * 2f / Steps;
				Vector2 at = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle) * .7071f) * TownReach * unit;
				if (step == 0)
					paint.MoveTo(at);
				else
					paint.LineTo(at);
			}

			paint.ClosePath();
			paint.fillColor = new Color(_routeDeliveryColor.r, _routeDeliveryColor.g, _routeDeliveryColor.b, .1f);
			paint.Fill();
			paint.strokeColor = new Color(_whiteColor.r, _whiteColor.g, _whiteColor.b, .9f);
			paint.lineWidth = .3f * unit;
			paint.Stroke();
		}

		private void DrawRoute(Painter2D paint, Rect rect, Route route, Color color, float unit)
		{
			const int Steps = 32;
			_points.Clear();
			float segmentStart = 0f;
			for (int stop = 1; stop < route.Stops.Length; stop++)
			{
				int duration = route.SegmentTicks[stop - 1];
				for (int step = stop > 1 ? 1 : 0; step <= Steps; step++)
				{
					Vector2 place = _roads.Follow(route, segmentStart + duration * (step / (float)Steps)).Place;
					_points.Add(new Vector2(place.x * rect.width, place.y * rect.height));
				}

				segmentStart += duration;
			}

			if (_points.Count < 2)
				return;

			Stroke(paint, _points, new Color(color.r, color.g, color.b, .35f), 1.5f * unit);
			Stroke(paint, _points, color, .62f * unit);
			Dashed(paint, _points, .7f * unit, 1.2f * unit, Time.realtimeSinceStartup * 3f * unit,
				new Color(_whiteColor.r, _whiteColor.g, _whiteColor.b, .95f), .24f * unit);
			Endpoint(paint, _points[0], color, unit);
			Endpoint(paint, _points[_points.Count - 1], color, unit);
		}

		private void Endpoint(Painter2D paint, Vector2 at, Color color, float unit)
		{
			paint.BeginPath();
			paint.Arc(at, .8f * unit, Angle.Degrees(0), Angle.Degrees(360));
			paint.ClosePath();
			paint.fillColor = _whiteColor;
			paint.Fill();
			paint.strokeColor = color;
			paint.lineWidth = .36f * unit;
			paint.Stroke();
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

		private sealed class Marker
		{
			internal readonly Button Button;
			internal readonly Label Name;
			internal readonly Label Badge;
			internal readonly VisualElement DepotIcon;
			internal readonly VisualElement ColdIcon;
			internal readonly VisualElement FlagIcon;

			internal Marker(Town town, Action<int> select, VisualElement parent)
			{
				// Taps arrive through the map gestures. The button action serves keyboard and gamepad submits.
				Button = Ui.Btn(parent, "town", () => select(town.Id));
				Button.tooltip = town.Name;
				FlagIcon = Ui.Icon(Button, "flag", "town-icon town-flag");
				Name = Ui.Text(Button, town.Name, "town-name");
				DepotIcon = Ui.Icon(Button, "warehouse", "town-icon town-depot-icon");
				ColdIcon = Ui.Icon(Button, "snowflake", "town-icon town-cold-icon");
				Badge = Ui.Text(Button, "", "town-badge");
			}
		}
	}
}
