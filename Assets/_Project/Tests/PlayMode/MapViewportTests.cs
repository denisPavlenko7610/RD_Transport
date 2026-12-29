using NUnit.Framework;
using RDTransport.UI;
using UnityEngine;

namespace RDTransport.Tests
{
	public sealed class MapViewportTests
	{
		private static readonly Vector2 View = new(900, 400);

		[Test]
		public void MapCoversTheViewAndPanStopsAtEveryEdge()
		{
			MapViewport viewport = Create();
			foreach (Vector2 push in new[] { new Vector2(9000, 9000), new Vector2(-9000, -9000), new Vector2(9000, -9000) })
			{
				viewport.Pan(push);
				AssertCovers(viewport);
			}
		}

		[Test]
		public void ZoomKeepsThePlaceUnderTheFingersAndRespectsLimits()
		{
			MapViewport viewport = Create();
			Vector2 fingers = new(300, 220);
			Vector2 place = viewport.PlaceAt(fingers);

			viewport.ZoomAt(fingers, 2f);
			Assert.That(viewport.Zoom, Is.EqualTo(2f).Within(.001f));
			Assert.That(Vector2.Distance(viewport.PlaceAt(fingers), place), Is.LessThan(.001f));

			viewport.ZoomAt(fingers, 100f);
			Assert.That(viewport.Zoom, Is.EqualTo(MapViewport.MaxZoom));

			viewport.ZoomAt(fingers, .0001f);
			Assert.That(viewport.Zoom, Is.EqualTo(1f));
			AssertCovers(viewport);
		}

		[Test]
		public void FocusCentersThePlaceAndStops()
		{
			MapViewport viewport = Create();
			Vector2 place = new(.47f, .44f);
			viewport.Focus(place, 2f);
			Run(viewport);

			Assert.That(viewport.Moving, Is.False);
			Assert.That(Vector2.Distance(viewport.PointOf(place), View * .5f), Is.LessThan(1f));
		}

		[Test]
		public void ReleasedDragGlidesAndComesToRestInsideTheMap()
		{
			MapViewport viewport = Create();
			viewport.ZoomAt(View * .5f, 3f);
			for (int step = 0; step < 6; step++)
				viewport.Drag(new Vector2(-12, 4), .016f);

			Vector2 released = viewport.Offset;
			viewport.Step(.016f);
			Assert.That(viewport.Offset.x, Is.LessThan(released.x));

			Run(viewport);
			Assert.That(viewport.Moving, Is.False);
			AssertCovers(viewport);
		}

		[Test]
		public void ResizeKeepsTheSamePlaceInTheMiddle()
		{
			MapViewport viewport = Create();
			viewport.ZoomAt(View * .5f, 2f);
			viewport.LookAt(new Vector2(.6f, .5f));
			viewport.Resize(new Vector2(700, 500));

			Assert.That(Vector2.Distance(viewport.PlaceAt(new Vector2(350, 250)), new Vector2(.6f, .5f)), Is.LessThan(.001f));
		}

		private static MapViewport Create()
		{
			MapViewport viewport = new();
			viewport.Resize(View);
			return viewport;
		}

		private static void Run(MapViewport viewport)
		{
			for (int step = 0; step < 300 && viewport.Moving; step++)
				viewport.Step(.016f);
		}

		private static void AssertCovers(MapViewport viewport)
		{
			Vector2 end = viewport.Offset + viewport.BaseSize * viewport.Zoom;
			Assert.That(viewport.Offset.x, Is.LessThanOrEqualTo(.01f));
			Assert.That(viewport.Offset.y, Is.LessThanOrEqualTo(.01f));
			Assert.That(end.x, Is.GreaterThanOrEqualTo(viewport.ViewSize.x - .01f));
			Assert.That(end.y, Is.GreaterThanOrEqualTo(viewport.ViewSize.y - .01f));
		}
	}
}
