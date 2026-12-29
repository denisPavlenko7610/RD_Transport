using UnityEngine;

namespace RDTransport.UI
{
	/// <summary>
	/// Pan and zoom state of the map, free of UI elements. At zoom 1 the map just covers the view, and the view
	/// never leaves the map. Positions named "point" are in view pixels; positions named "place" are map fractions.
	/// </summary>
	public sealed class MapViewport
	{
		public const float Aspect = 16f / 9f;
		public const float MaxZoom = 4f;

		private const float InertiaDamping = 5f;
		private const float FocusSpeed = 9f;
		private const float StopSpeed = 12f;
		private const float VelocityWindow = .08f;

		private Vector2 _velocity;
		private Vector2 _focus;
		private float _focusZoom;
		private bool _focusing;

		public Vector2 ViewSize { get; private set; }
		public Vector2 BaseSize { get; private set; }
		public Vector2 Offset { get; private set; }
		public float Zoom { get; private set; } = 1f;
		public bool Moving => _focusing || _velocity != Vector2.zero;

		private Vector2 Center => PlaceAt(ViewSize * .5f);

		public void Resize(Vector2 viewSize)
		{
			if (viewSize.x <= 0 || viewSize.y <= 0)
				return;

			Vector2 center = BaseSize.x > 0 ? Center : new Vector2(.5f, .5f);
			ViewSize = viewSize;
			float width = Mathf.Max(viewSize.x, viewSize.y * Aspect);
			BaseSize = new Vector2(width, width / Aspect);
			LookAt(center);
		}

		public Vector2 PointOf(Vector2 place) => Offset + Vector2.Scale(place, BaseSize) * Zoom;

		public Vector2 PlaceAt(Vector2 point)
		{
			Vector2 local = (point - Offset) / Zoom;
			return new Vector2(local.x / BaseSize.x, local.y / BaseSize.y);
		}

		public void Stop()
		{
			_velocity = Vector2.zero;
			_focusing = false;
		}

		public void Pan(Vector2 delta)
		{
			_focusing = false;
			Offset = Clamp(Offset + delta);
		}

		/// <summary>Pans with a finger and remembers its speed, so the map can glide after release.</summary>
		public void Drag(Vector2 delta, float seconds)
		{
			Pan(delta);
			if (seconds <= 0)
				return;

			float weight = Mathf.Clamp01(seconds / VelocityWindow);
			_velocity = Vector2.Lerp(_velocity, delta / seconds, weight);
		}

		public void ZoomAt(Vector2 point, float factor)
		{
			Stop();
			SetZoom(point, Zoom * factor);
		}

		public void LookAt(Vector2 place)
		{
			Offset = Clamp(ViewSize * .5f - Vector2.Scale(place, BaseSize) * Zoom);
		}

		/// <summary>Moves smoothly until the place is in the middle of the view, or as close as the map edge allows.</summary>
		public void Focus(Vector2 place, float zoom)
		{
			_velocity = Vector2.zero;
			_focus = place;
			_focusZoom = Mathf.Clamp(zoom, 1f, MaxZoom);
			_focusing = true;
		}

		public void Step(float seconds)
		{
			if (seconds <= 0)
				return;

			if (_focusing)
			{
				StepFocus(seconds);
				return;
			}

			if (_velocity == Vector2.zero)
				return;

			Vector2 before = Offset;
			Vector2 wanted = _velocity * seconds;
			Offset = Clamp(Offset + wanted);
			Vector2 moved = Offset - before;

			// An axis that met the map edge stops, so the map does not stick to the edge while it still glides.
			if (!Mathf.Approximately(moved.x, wanted.x))
				_velocity.x = 0;

			if (!Mathf.Approximately(moved.y, wanted.y))
				_velocity.y = 0;

			_velocity *= Mathf.Exp(-InertiaDamping * seconds);
			if (_velocity.magnitude < StopSpeed)
				_velocity = Vector2.zero;
		}

		private void StepFocus(float seconds)
		{
			float share = 1f - Mathf.Exp(-FocusSpeed * seconds);
			SetZoom(ViewSize * .5f, Mathf.Lerp(Zoom, _focusZoom, share));
			Vector2 target = Clamp(ViewSize * .5f - Vector2.Scale(_focus, BaseSize) * Zoom);
			Offset = Vector2.Lerp(Offset, target, share);
			if ((Offset - target).magnitude > .5f || Mathf.Abs(Zoom - _focusZoom) > .002f)
				return;

			SetZoom(ViewSize * .5f, _focusZoom);
			LookAt(_focus);
			_focusing = false;
		}

		private void SetZoom(Vector2 point, float zoom)
		{
			Vector2 place = PlaceAt(point);
			Zoom = Mathf.Clamp(zoom, 1f, MaxZoom);
			Offset = Clamp(point - Vector2.Scale(place, BaseSize) * Zoom);
		}

		private Vector2 Clamp(Vector2 offset)
		{
			Vector2 lowest = ViewSize - BaseSize * Zoom;
			return new Vector2(Mathf.Clamp(offset.x, Mathf.Min(0, lowest.x), 0), Mathf.Clamp(offset.y, Mathf.Min(0, lowest.y), 0));
		}
	}
}
