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
		public void RouteFindsFastestCheapestPathForEveryTownAndUpgradeLevel()
		{
			foreach (TruckType type in Region.TruckTypes)
			{
				for (int speedLevel = 0; speedLevel <= UpgradeRules.MaxLevel; speedLevel++)
				{
					for (int economyLevel = 0; economyLevel <= UpgradeRules.MaxLevel; economyLevel++)
					{
						int speedPercent = type.Speed * (100 + speedLevel * 15) / 100;
						int roadCostPercent = type.RoadCost * (100 - economyLevel * 10) / 100;
						for (int origin = 0; origin < Region.Towns.Count; origin++)
						{
							for (int destination = 0; destination < Region.Towns.Count; destination++)
							{
								Route route = Region.FindRoute(origin, destination, speedPercent, roadCostPercent);
								(int ticks, int cost) = FindBestRoute(origin, destination, speedPercent, roadCostPercent);
								string context = $"{type.Name}, speed {speedLevel}, economy {economyLevel}, {origin} to {destination}";

								Assert.That(route.Ticks, Is.EqualTo(ticks), context);
								Assert.That(route.Cost, Is.EqualTo(cost), context);
							}
						}
					}
				}
			}
		}

		[Test]
		public void RouteRoundsEachRoadAndUsesCostToBreakTimeTies()
		{
			Route tied = Region.FindRoute(0, 3, 2000, 100);

			Assert.That(tied.Stops, Is.EqualTo(new[] { 0, 2, 3 }));
			Assert.That(tied.Ticks, Is.EqualTo(2));
			Assert.That(tied.Cost, Is.EqualTo(135));

			Route rounded = Region.FindRoute(0, 4, 100, 33);
			Assert.That(rounded.Stops, Is.EqualTo(new[] { 0, 2, 4 }));
			Assert.That(rounded.Cost, Is.EqualTo(51));
		}

		[Test]
		public void DispatchQuoteMatchesTheCashLedgerForEveryAvailableContractRouteAndUpgradeLevel()
		{
			for (int order = 0; order < Region.Contracts.Count; order++)
			{
				Contract contract = Region.Contracts[order];
				for (int typeIndex = 0; typeIndex < Region.TruckTypes.Count; typeIndex++)
				{
					TruckType type = Region.TruckTypes[typeIndex];
					if (!type.Supports(contract.CargoClass) || contract.Volume > type.Capacity + UpgradeRules.MaxLevel * 2)
						continue;

					for (int speedLevel = 0; speedLevel <= UpgradeRules.MaxLevel; speedLevel++)
					{
						for (int economyLevel = 0; economyLevel <= UpgradeRules.MaxLevel; economyLevel++)
						{
							for (int startingTown = 0; startingTown < Region.Towns.Count; startingTown++)
							{
								CompanySnapshot snapshot = DispatchSession.NewCompany();
								snapshot.trucks = new[]
								{
									new TruckSnapshot(),
									new TruckSnapshot
									{
										type = typeIndex,
										town = startingTown,
										upgrades = new TruckLevels
										{
											capacity = UpgradeRules.MaxLevel,
											speed = speedLevel,
											economy = economyLevel
										}
									}
								};
								DispatchSession session = new(snapshot);
								string context = $"Contract {order} ({contract.Origin} to {contract.Destination}), truck {type.Name}, " +
								                $"speed {speedLevel}, economy {economyLevel}, starting town {startingTown}";

								Assert.That(session.Accept(order), Is.True, context);
								DispatchQuote quote = session.Quote(order, 1);
								int cashBeforeDispatch = session.Cash;

								Assert.That(session.Dispatch(order, 1), Is.True, context);
								Assert.That(session.Cash, Is.EqualTo(cashBeforeDispatch - quote.Cost), context);
							}
						}
					}
				}
			}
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

		private static (int Ticks, int Cost) FindBestRoute(int origin, int destination, int speedPercent,
			int roadCostPercent)
		{
			int bestTicks = int.MaxValue;
			int bestCost = int.MaxValue;
			bool[] visited = new bool[Region.Towns.Count];
			visited[origin] = true;
			ExploreRoutes(origin, destination, speedPercent, roadCostPercent, visited, 0, 0, ref bestTicks, ref bestCost);
			return (bestTicks, bestCost);
		}

		private static void ExploreRoutes(int current, int destination, int speedPercent, int roadCostPercent,
			bool[] visited, int ticks, int cost, ref int bestTicks, ref int bestCost)
		{
			if (current == destination)
			{
				if (ticks < bestTicks || (ticks == bestTicks && cost < bestCost))
				{
					bestTicks = ticks;
					bestCost = cost;
				}

				return;
			}

			foreach (Road road in Region.Roads)
			{
				int next = road.From == current ? road.To : road.To == current ? road.From : -1;
				if (next < 0 || visited[next])
					continue;

				visited[next] = true;
				int nextTicks = ticks + RoundUp(road.Ticks * 100, speedPercent);
				int nextCost = cost + RoundUp(road.Cost * roadCostPercent, 100);
				ExploreRoutes(next, destination, speedPercent, roadCostPercent, visited, nextTicks, nextCost,
					ref bestTicks, ref bestCost);
				visited[next] = false;
			}
		}

		private static int RoundUp(int value, int divisor) => (value + divisor - 1) / divisor;
	}
}