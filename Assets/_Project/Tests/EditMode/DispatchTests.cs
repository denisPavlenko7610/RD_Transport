using NUnit.Framework;
using RDTransport.Application;
using RDTransport.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace RDTransport.Tests
{
	public sealed class DispatchTests
	{
		[Test]
		public void BuildSceneHasDispatchBootstrapAndUiAssets()
		{
			const string path = "Assets/_Project/Scenes/Dispatch.unity";
			Assert.That(EditorBuildSettings.scenes[0].enabled, Is.True);
			Assert.That(EditorBuildSettings.scenes[0].path, Is.EqualTo(path));
			Scene scene = SceneManager.GetSceneByPath(path);
			bool opened = !scene.isLoaded;
			if (opened)
			{
				scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
			}

			try
			{
				GameObject root = System.Array.Find(
					scene.GetRootGameObjects(),
					item => item.name == "Dispatch Bootstrap"
				);
				Assert.That(root, Is.Not.Null);
				MonoBehaviour bootstrap = root.GetComponent<MonoBehaviour>();
				Assert.That(bootstrap, Is.Not.Null);
				Assert.That(bootstrap.GetType().FullName, Is.EqualTo("RDTransport.Bootstrap.DispatchBootstrap"));
				using SerializedObject settings = new(bootstrap);
				Assert.That(settings.FindProperty("_styleSheet").objectReferenceValue, Is.TypeOf<StyleSheet>());
				Assert.That(Resources.Load<ThemeStyleSheet>("DispatchTheme"), Is.Not.Null);
			}
			finally
			{
				if (opened)
				{
					EditorSceneManager.CloseScene(scene, true);
				}
			}
		}

		[Test]
		public void RouteUsesFastestConnectedRoads()
		{
			Route route = Region.FindRoute(0, 4);

			Assert.That(route.Stops, Is.EqualTo(new[] { 0, 2, 4 }));
			Assert.That(route.Ticks, Is.EqualTo(23));
			Assert.That(route.Cost, Is.EqualTo(150));
		}

		[Test]
		public void RestoredTripSettlesOnceAtArrival()
		{
			DispatchSession session = new(DispatchSession.NewCompany());
			Assert.That(session.Accept(0), Is.True);
			Assert.That(session.Dispatch(0, 0), Is.True);
			session.Advance();

			DispatchSession restored = new(session.Capture());
			Assert.That(restored.Status(0), Is.EqualTo(OrderStatus.InTransit));
			Assert.That(restored.Cash, Is.EqualTo(620));

			while (restored.Tick < 12)
				restored.Advance();

			Assert.That(restored.Status(0), Is.EqualTo(OrderStatus.Delivered));
			Assert.That(restored.Truck(0).town, Is.EqualTo(1));
			restored.Advance();
			Assert.That(restored.Cash, Is.EqualTo(920));
		}

		[Test]
		public void InvalidDispatchLeavesCashAndCargoUntouched()
		{
			DispatchSession session = new(DispatchSession.NewCompany());
			Assert.That(session.Accept(9), Is.True);

			Assert.That(session.Dispatch(9, 0), Is.False);
			Assert.That(session.Status(9), Is.EqualTo(OrderStatus.Accepted));
			Assert.That(session.Cash, Is.EqualTo(700));
			Assert.That(session.Truck(0).order, Is.EqualTo(-1));
		}

		[Test]
		public void DeadlineArrivalPaysFullAndLateArrivalPaysHalf()
		{
			CompanySnapshot save = DispatchSession.NewCompany();
			save.tick = 33;
			DispatchSession session = new(save);

			Assert.That(session.Quote(0, 0).Payout, Is.EqualTo(300));
			Assert.That(session.Accept(0), Is.True);
			session.Advance();
			Assert.That(session.Quote(0, 0).Payout, Is.EqualTo(150));
			Assert.That(session.Dispatch(0, 0), Is.True);

			while (session.Tick < 46)
				session.Advance();

			Assert.That(session.Payout(0), Is.EqualTo(150));
		}

		[Test]
		public void RejectsSaveWithUnassignedInTransitCargo()
		{
			CompanySnapshot save = DispatchSession.NewCompany();
			save.orders[0] = OrderStatus.InTransit;

			Assert.That(CompanySaveRules.IsValid(save), Is.False);
		}
	}
}