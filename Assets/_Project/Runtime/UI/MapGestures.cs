using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace RDTransport.UI
{
	/// <summary>
	/// Turns touches and the mouse into map movement: one finger drags, two fingers or the wheel zoom, a tap selects,
	/// and a double tap centers. The map owns every press, so a drag that starts on a town never selects it.
	/// </summary>
	internal sealed class MapGestures
	{
		private const float DragThreshold = 8f;
		private const float DoubleTapSeconds = .32f;
		private const float DoubleTapDistance = 36f;
		private const float DoubleTapZoom = 1.7f;
		private const float WheelStep = .12f;
		private const float HoldSeconds = .1f;

		private readonly VisualElement _surface;
		private readonly MapViewport _viewport;
		private readonly Action<Vector2> _tapped;
		private readonly Action _moved;
		private readonly Action _dragged;
		private readonly Dictionary<int, Vector2> _pointers = new();
		private Vector2 _pressPoint;
		private Vector2 _lastTapPoint;
		private float _lastTapTime = float.NegativeInfinity;
		private float _lastMoveTime;
		private float _lastStepTime;
		private bool _dragging;

		internal MapGestures(VisualElement surface, MapViewport viewport, Action<Vector2> tapped, Action moved, Action dragged)
		{
			_surface = surface;
			_viewport = viewport;
			_tapped = tapped;
			_moved = moved;
			_dragged = dragged;
			surface.RegisterCallback<PointerDownEvent>(OnDown, TrickleDown.TrickleDown);
			surface.RegisterCallback<PointerMoveEvent>(OnMove);
			surface.RegisterCallback<PointerUpEvent>(OnUp);
			surface.RegisterCallback<PointerCancelEvent>(evt => Release(evt.pointerId));
			surface.RegisterCallback<PointerCaptureOutEvent>(evt => Release(evt.pointerId));
			surface.RegisterCallback<WheelEvent>(OnWheel);
			_lastStepTime = Now;
			surface.schedule.Execute(Step).Every(0);
		}

		private static float Now => Time.realtimeSinceStartup;

		private void OnDown(PointerDownEvent evt)
		{
			if (evt.pointerType == UnityEngine.UIElements.PointerType.mouse && evt.button != 0)
				return;

			for (VisualElement target = evt.target as VisualElement; target != null && target != _surface; target = target.parent)
			{
				if (target.ClassListContains("map-control"))
					return;
			}

			evt.StopPropagation();
			if (_pointers.Count >= 2)
				return;

			Vector2 point = Local(evt.position);
			_viewport.Stop();
			if (_pointers.Count == 0)
			{
				_pressPoint = point;
				_dragging = false;
			}
			else
				_dragging = true;

			_pointers[evt.pointerId] = point;
			_lastMoveTime = Now;
			_surface.CapturePointer(evt.pointerId);
		}

		private void OnMove(PointerMoveEvent evt)
		{
			if (!_pointers.TryGetValue(evt.pointerId, out Vector2 previous))
				return;

			Vector2 point = Local(evt.position);
			if (_pointers.Count == 2)
			{
				Vector2 other = Other(evt.pointerId);
				_viewport.Pan((point - previous) * .5f);
				_viewport.ZoomAt((point + other) * .5f, Vector2.Distance(point, other) / Mathf.Max(1f, Vector2.Distance(previous, other)));
				_pointers[evt.pointerId] = point;
				_moved();
				_dragged();
				return;
			}

			if (!_dragging && Vector2.Distance(point, _pressPoint) < DragThreshold)
				return;

			// The first drag step starts at the threshold, so the map does not jump.
			Vector2 delta = _dragging ? point - previous : Vector2.zero;
			_dragging = true;
			_pointers[evt.pointerId] = point;
			_viewport.Drag(delta, Now - _lastMoveTime);
			_lastMoveTime = Now;
			_moved();
			_dragged();
		}

		private void OnUp(PointerUpEvent evt)
		{
			if (!_pointers.ContainsKey(evt.pointerId))
				return;

			bool tap = !_dragging && _pointers.Count == 1;
			if (Now - _lastMoveTime > HoldSeconds)
				_viewport.Stop();

			Vector2 point = Local(evt.position);
			_surface.ReleasePointer(evt.pointerId);
			Release(evt.pointerId);
			if (tap)
				Tap(point);
		}

		private void Tap(Vector2 point)
		{
			bool doubled = Now - _lastTapTime <= DoubleTapSeconds && Vector2.Distance(point, _lastTapPoint) <= DoubleTapDistance;
			_lastTapTime = doubled ? float.NegativeInfinity : Now;
			_lastTapPoint = point;
			if (doubled)
				_viewport.Focus(_viewport.PlaceAt(point), _viewport.Zoom * DoubleTapZoom);
			else
				_tapped(point);
		}

		private void OnWheel(WheelEvent evt)
		{
			evt.StopPropagation();
			_viewport.ZoomAt(Local(evt.mousePosition), Mathf.Exp(-Mathf.Clamp(evt.delta.y, -3f, 3f) * WheelStep));
			_moved();
		}

		private void Step()
		{
			float seconds = Mathf.Min(Now - _lastStepTime, .1f);
			_lastStepTime = Now;
			if (_pointers.Count > 0 || !_viewport.Moving)
				return;

			_viewport.Step(seconds);
			_moved();
		}

		private void Release(int pointerId)
		{
			_pointers.Remove(pointerId);
			_lastMoveTime = Now;
		}

		private Vector2 Other(int pointerId)
		{
			foreach (KeyValuePair<int, Vector2> pointer in _pointers)
			{
				if (pointer.Key != pointerId)
					return pointer.Value;
			}

			return Vector2.zero;
		}

		private Vector2 Local(Vector3 position) => _surface.WorldToLocal((Vector2)position);
	}
}
