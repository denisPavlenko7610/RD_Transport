#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using Action = System.Action;
using RDTransport.Application;
using RDTransport.Core;
using RDTransport.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace RDTransport.Tests
{
	public sealed class DispatchViewTests
	{
		private const float BodyContrast = 4.5f;
		private const float IconContrast = 3f;

		private GameObject _host;
		private PanelSettings _settings;
		private RenderTexture _target;
		private VisualElement _root;
		private DispatchSession _session;
		private DispatchScreen _screen;

		[UnitySetUp]
		public IEnumerator SetUp()
		{
			_target = new RenderTexture(1280, 720, 24);
			_settings = ScriptableObject.CreateInstance<PanelSettings>();
			_settings.themeStyleSheet = Resources.Load<ThemeStyleSheet>("DispatchTheme");
			_settings.targetTexture = _target;
			_host = new GameObject("Dispatch view test");
			_host.SetActive(false);
			UIDocument document = _host.AddComponent<UIDocument>();
			document.panelSettings = _settings;
			_host.SetActive(true);
			_root = document.rootVisualElement;
			_root.AddToClassList("dispatch");
			_root.styleSheets.Add(AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/_Project/UI/Dispatch.uss"));

			CompanySnapshot company = DispatchSession.NewCompany();
			_session = new DispatchSession(company);
			_screen = new DispatchScreen(_root, _session, () => { }, _ => { });
			yield return null;
			yield return null;
		}

		[TearDown]
		public void TearDown()
		{
			Object.DestroyImmediate(_host);
			Object.DestroyImmediate(_settings);
			_target.Release();
			Object.DestroyImmediate(_target);
		}

		[UnityTest]
		public IEnumerator RenewableOfferUpdatesSelectedCardAndAddsReplacement()
		{
			int id = Region.Contracts.Count;
			_screen.ShowTown(Region.Home);
			_screen.ShowOrder(id);
			long midnight = DayClock.MinutesPerDay - DayClock.StartMinute;
			while (_session.Tick < midnight)
				_session.Advance();

			_screen.Refresh();
			yield return null;

			Assert.That(_root.Q<Label>(className: "details-title").text, Is.EqualTo(_session.Contracts[id].Cargo));
			Assert.That(_session.Accept(id), Is.True);
			int replacement = _session.Contracts.Count - 1;
			_screen.ShowOrder(replacement);
			yield return null;

			Assert.That(_root.Q<Label>(className: "details-title").text, Is.EqualTo(_session.Contracts[replacement].Cargo));
		}

		[UnityTest]
		public IEnumerator TapOnATownSelectsIt()
		{
			Vector2 town = TagCenter(3);
			Send(EventType.MouseDown, town);
			Send(EventType.MouseUp, town);
			yield return null;

			Assert.That(Selected(), Is.EqualTo("Foxbridge"));
		}

		[UnityTest]
		public IEnumerator DragThatStartsOnATownMovesTheMapAndSelectsNothing()
		{
			_screen.ShowTown(Region.Home);
			yield return null;
			yield return null;

			Vector2 start = TagCenter(2);
			float before = TagCenter(2).x;
			Send(EventType.MouseDown, start);
			for (int step = 1; step <= 6; step++)
			{
				Send(EventType.MouseDrag, start + new Vector2(-10 * step, 0));
				yield return null;
			}

			Send(EventType.MouseUp, start + new Vector2(-60, 0));
			yield return null;

			Assert.That(TagCenter(2).x, Is.LessThan(before - 20f));
			Assert.That(Selected(), Is.EqualTo("Alder Quay"));
		}

		[UnityTest]
		public IEnumerator DragPastEightDpSlopMovesTheMapWithoutSelectingATown()
		{
			_screen.ShowTown(Region.Home);
			yield return null;
			yield return null;

			Vector2 start = TagCenter(2);
			float before = start.x;
			Send(EventType.MouseDown, start);
			Send(EventType.MouseDrag, start + new Vector2(-9f, 0f));
			Send(EventType.MouseDrag, start + new Vector2(-18f, 0f));
			yield return null;
			Send(EventType.MouseUp, start + new Vector2(-18f, 0f));
			yield return null;

			Assert.That(TagCenter(2).x, Is.LessThan(before - 1f));
			Assert.That(Selected(), Is.EqualTo("Alder Quay"));
		}

		[UnityTest]
		public IEnumerator DragWithinEightDpSlopStillSelectsATown()
		{
			Vector2 start = TagCenter(3);
			float before = TagCenter(2).x;
			Send(EventType.MouseDown, start);
			Send(EventType.MouseDrag, start + new Vector2(7f, 0f));
			Send(EventType.MouseUp, start + new Vector2(7f, 0f));
			yield return null;

			Assert.That(Selected(), Is.EqualTo("Foxbridge"));
			Assert.That(TagCenter(2).x, Is.EqualTo(before).Within(.1f));
		}

		[UnityTest]
		public IEnumerator DragStartedOnTheSidePanelDoesNotMoveTheMap()
		{
			_screen.ShowTown(Region.Home);
			yield return null;
			yield return null;

			float before = TagCenter(2).x;
			Vector2 start = _root.Q(className: "side").worldBound.center;
			Send(EventType.MouseDown, start);
			Send(EventType.MouseDrag, start + new Vector2(-180f, 0f));
			Send(EventType.MouseUp, start + new Vector2(-180f, 0f));
			yield return null;

			Assert.That(TagCenter(2).x, Is.EqualTo(before).Within(.1f));
			Assert.That(Selected(), Is.EqualTo("Alder Quay"));
		}

		[UnityTest]
		public IEnumerator TwoFingerPinchZoomsTheMap()
		{
			yield return null;
			yield return null;

			VisualElement map = _root.Q(className: "map");
			Vector2 center = map.worldBound.center;
			Vector2 first = center + new Vector2(-50f, 0f);
			Vector2 second = center + new Vector2(50f, 0f);
			float before = Vector2.Distance(TagCenter(0), TagCenter(3));

			SendTouch(TouchPhase.Began, 0, first);
			SendTouch(TouchPhase.Began, 1, second);
			SendTouch(TouchPhase.Moved, 1, center + new Vector2(70f, 0f));
			yield return null;
			SendTouch(TouchPhase.Ended, 0, first);
			SendTouch(TouchPhase.Ended, 1, center + new Vector2(70f, 0f));
			yield return null;

			Assert.That(Vector2.Distance(TagCenter(0), TagCenter(3)), Is.GreaterThan(before * 1.05f));
		}

		[UnityTest]
		public IEnumerator LostPointerDoesNotSelectATownOnALateRelease()
		{
			_screen.ShowTown(Region.Home);
			yield return null;
			yield return null;

			Vector2 start = TagCenter(3);
			float before = TagCenter(2).x;
			SendTouch(TouchPhase.Began, 0, start);
			SendTouch(TouchPhase.Canceled, 0, start + new Vector2(24f, 0f));
			SendTouch(TouchPhase.Ended, 0, start + new Vector2(24f, 0f));
			yield return null;

			Assert.That(Selected(), Is.EqualTo("Alder Quay"));
			Assert.That(TagCenter(2).x, Is.EqualTo(before).Within(.1f));
		}

		[UnityTest]
		public IEnumerator VehicleTurnsThroughRoundaboutAndReachesDestinationAtQuotedMinute()
		{
			CompanySnapshot company = DispatchSession.NewCompany();
			company.trucks = new[] { company.trucks[0], new TruckSnapshot { town = 5 } };
			_session = CreateScreen(company);
			Assert.That(_session.Accept(5), Is.True);
			Assert.That(_session.Dispatch(5, 1), Is.True);
			_screen.Refresh();
			DispatchQuote quote = _session.ActiveTrip(_session.Truck(1));
			Assert.That(quote.Delivery.Stops, Is.EqualTo(new[] { 5, 2, 0 }));

			int junctionTick = quote.Pickup.Ticks + quote.Delivery.SegmentTicks[0];
			for (int tick = 0; tick < junctionTick - 1; tick++)
				_session.Advance();

			_session.Advance();
			_screen.DrawVehicles(0f);
			yield return null;
			yield return null;
			VisualElement map = _root.Q(className: "map");
			VisualElement truck = map.Query<VisualElement>(className: "route-vehicle").AtIndex(1);
			VisualElement ground = map.Q(className: "map-ground");
			Vector2 junction = Vector2.Scale(new Vector2(Region.Towns[2].X, Region.Towns[2].Y), ground.worldBound.size);
			Assert.That(Vector2.Distance(VehiclePlacePixels(truck, ground), junction), Is.GreaterThan(6f),
				"The truck should follow a roundabout curve instead of passing through the town center.");

			while (_session.Tick < quote.Arrival - 1)
				_session.Advance();

			_screen.Refresh();
			_screen.DrawVehicles(1f);
			yield return null;
			yield return null;

			Vector2 destination = Vector2.Scale(new Vector2(Region.Towns[0].X, Region.Towns[0].Y), ground.worldBound.size);
			Assert.That(Vector2.Distance(VehiclePlacePixels(truck, ground), destination), Is.LessThan(6f),
				"The truck must reach the quoted destination at the quote's arrival minute.");
		}

		[UnityTest]
		public IEnumerator VehiclesOnTheSameRoadKeepVisualSpacing()
		{
			CompanySnapshot company = DispatchSession.NewCompany();
			company.trucks = new[] { company.trucks[0], new TruckSnapshot { type = Region.Reefer } };
			_session = CreateScreen(company);
			Assert.That(_session.Accept(0), Is.True);
			Assert.That(_session.Accept(12), Is.True);
			Assert.That(_session.Dispatch(0, 0), Is.True);
			Assert.That(_session.Dispatch(12, 1), Is.True);
			_screen.Refresh();
			_screen.DrawVehicles(0f);
			yield return null;
			yield return null;
			AssertVehiclesSeparated("Vehicles should be spaced from the moment they leave the same town.");

			for (int tick = 0; tick < 6; tick++)
				_session.Advance();

			_screen.DrawVehicles(.5f);
			yield return null;
			yield return null;
			AssertVehiclesSeparated("Vehicles following the same road should not occupy the same space.");
		}

		[UnityTest]
		public IEnumerator OpposingVehiclesOnTheSameRoadUseSeparateLanes()
		{
			CompanySnapshot company = DispatchSession.NewCompany();
			company.trucks = new[] { company.trucks[0], new TruckSnapshot { town = 1 } };
			_session = CreateScreen(company);
			Assert.That(_session.Accept(0), Is.True);
			Assert.That(_session.Accept(1), Is.True);
			Assert.That(_session.Dispatch(0, 0), Is.True);
			Assert.That(_session.Dispatch(1, 1), Is.True);

			for (int tick = 0; tick < 6; tick++)
				_session.Advance();

			_screen.Refresh();
			_screen.DrawVehicles(.5f);
			yield return null;
			yield return null;

			AssertVehiclesSeparated("Opposing vehicles should use separated lanes instead of overlapping on the road.");
		}

		[UnityTest]
		public IEnumerator FollowingSelectedVehicleTracksItUntilTheMapIsDragged()
		{
			Assert.That(_session.Accept(0), Is.True);
			Assert.That(_session.Dispatch(0, 0), Is.True);
			for (int tick = 0; tick < 6; tick++)
				_session.Advance();

			_screen.Refresh();
			VisualElement map = _root.Q(className: "map");
			for (int zoom = 0; zoom < 3; zoom++)
				SendWheel(map.worldBound.center, -3f);

			Assert.That(_session.Truck(0).Driving, Is.True);
			Button follow = FindButton("Follow vehicle");
			Assert.That(follow.resolvedStyle.display, Is.EqualTo(DisplayStyle.Flex));
			Click(follow);
			Assert.That(follow.text, Is.EqualTo("Stop following"));
			yield return null;
			SendWheel(map.worldBound.center, -3f);
			Assert.That(follow.text, Is.EqualTo("Stop following"), "Zooming should not stop the vehicle follow.");

			for (int frame = 0; frame < 4; frame++)
			{
				if (frame > 1 && frame % 2 == 0)
					_session.Advance();

				_screen.DrawVehicles(frame % 2 == 0 ? .25f : .75f);
				yield return null;

				Vector2 vehicle = map.Q(className: "route-vehicle").worldBound.center;
				Assert.That(Vector2.Distance(vehicle, map.worldBound.center), Is.LessThan(60f),
					$"Vehicle {vehicle}, map {map.worldBound}, ground {map.Q(className: "map-ground").worldBound}");
				AssertMapCoversView(map);
			}

			Assert.That(FindButton("Stop following"), Is.Not.Null);
			Vector2 start = map.worldBound.center;
			Send(EventType.MouseDown, start);
			Send(EventType.MouseDrag, start + new Vector2(-24f, 0f));
			Send(EventType.MouseUp, start + new Vector2(-24f, 0f));
			yield return null;

			Assert.That(FindButton("Follow vehicle"), Is.Not.Null);
			AssertMapCoversView(map);
		}

		[UnityTest]
		public IEnumerator TownLabelsDoNotOverlapAtFiveZoomLevels()
		{
			_root.style.width = 500f;
			_root.style.height = 260f;
			Assert.That(_session.Accept(0), Is.True);
			Assert.That(_session.Dispatch(0, 0), Is.True);
			_screen.ShowTown(Region.Home);
			yield return null;
			yield return null;

			VisualElement map = _root.Q(className: "map");
			float[] zoomLevels = { 1f, 1.4f, 2f, 2.8f, MapViewport.MaxZoom };
			float previousZoom = zoomLevels[0];
			for (int index = 0; index < zoomLevels.Length; index++)
			{
				float zoom = zoomLevels[index];
				if (index > 0)
				{
					SendWheel(map.worldBound.center, -Mathf.Log(zoom / previousZoom) / .12f);
					yield return null;
					yield return null;
				}

				Label selected = _root.Q(className: "town-selected").Q<Label>(className: "town-name");
				Assert.That(selected.resolvedStyle.visibility, Is.EqualTo(Visibility.Visible),
					$"The selected town label must remain visible at {zoom}x.");
				if (index == 0)
				{
					List<Label> hiddenNames = map.Query<Label>(className: "town-name").ToList()
						.FindAll(label => label.resolvedStyle.visibility == Visibility.Hidden);
					Assert.That(hiddenNames.Count, Is.GreaterThan(0),
						"A lower-priority town label should hide when the compact overview leaves no room.");
					yield return new WaitForSecondsRealtime(.2f);
					Assert.That(hiddenNames[0].parent.resolvedStyle.backgroundColor.a, Is.Zero, "A hidden name should not leave an empty tag.");
					Assert.That(map.customStyle.TryGetValue(new CustomStyleProperty<Color>("--map-delivery"), out Color route), Is.True);
					Assert.That(route.r, Is.GreaterThan(.9f), "The delivery route should be orange.");
				}

				AssertNoMapLabelOverlaps(map, zoom);
				previousZoom = zoom;
			}
		}

		[UnityTest]
		public IEnumerator ThemeSwitchKeepsTextAndIconsReadableOnEveryPage()
		{
			_session.Accept(0);
			_session.Accept(12);
			List<string> failures = new();
			List<string> iconFailures = new();
			List<string> disabledContrasts = new();
			Color light = default;
			foreach (ThemeChoice theme in new[] { ThemeChoice.Light, ThemeChoice.Dark })
			{
				_screen.SetTheme(theme);
				for (int page = 0; page < 4; page++)
				{
					_screen.ShowTab(page);
					foreach (int order in new[] { 0, 1, 12 })
					{
						_screen.ShowOrder(order);

						// Color transitions take up to 0.35 seconds.
						yield return new WaitForSecondsRealtime(.4f);
						CheckContrast(theme, failures);
						CheckIconContrast(theme, iconFailures, disabledContrasts);
					}
				}

				_screen.OpenShop();
				yield return new WaitForSecondsRealtime(.4f);
				CheckContrast(theme, failures);
				CheckIconContrast(theme, iconFailures, disabledContrasts);
				_screen.CloseShop();
				Color paper = _root.Q(className: "side").resolvedStyle.backgroundColor;
				if (theme == ThemeChoice.Light)
					light = paper;
				else
					Assert.That(paper, Is.Not.EqualTo(light));
			}

			Assert.That(failures, Is.Empty, string.Join("\n", failures));
			Assert.That(iconFailures, Is.Empty, string.Join("\n", iconFailures));
			Assert.That(disabledContrasts.Exists(sample => sample.StartsWith("Light disabled text ")), Is.True,
				"Light-theme disabled text should be measured.");
			Assert.That(disabledContrasts.Exists(sample => sample.StartsWith("Dark disabled text ")), Is.True,
				"Dark-theme disabled text should be measured.");
			TestContext.WriteLine("Disabled contrast samples: " + string.Join("; ", disabledContrasts));
		}

		[UnityTest]
		public IEnumerator LoadingPageMatchesTheSimulationFromFillToSale()
		{
			_screen.ShowTab(3);
			yield return null;
			yield return null;

			VisualElement row = _root.Q("load-imports");
			Click(row.Q<Button>(className: "load-fill"));
			yield return null;
			yield return null;
			Assert.That(row.Q<Label>(className: "load-amount").text, Is.EqualTo("6"));
			Assert.That(row.Q<Label>(className: "contract-route").text, Is.EqualTo("Left in town 12"));
			Assert.That(row.Q<Label>(className: "contract-due").text, Is.EqualTo("6 at $20"));
			Assert.That(_root.Q<Label>(className: "load-slots").text, Is.EqualTo("On board 6 of 6"));
			Assert.That(_root.Q<Label>(className: "load-free").text, Is.EqualTo("Free 0"));
			Assert.That(_session.StockLeft(0, 0), Is.EqualTo(18), "Goods stay in town until the vehicle leaves.");

			// A tap on the map chooses where to sell.
			_screen.ShowTown(3);
			TradePlan plan = _session.PlanTrade(0, 3, new Dictionary<int, int> { [0] = 6 });
			Assert.That(_root.Q(className: "load-target").Query<Label>().AtIndex(1).text, Is.EqualTo("Foxbridge"));
			List<Label> stats = _root.Q(className: "load-send").parent.Query<Label>(className: "stat-value").ToList();
			Assert.That(stats[0].text, Is.EqualTo($"${plan.Quote.Payout}"));
			Assert.That(stats[1].text, Is.EqualTo($"${plan.Quote.Cost}"));
			Assert.That(stats[4].text, Is.EqualTo("6"));
			Assert.That(stats[5].text, Is.EqualTo("0"));

			yield return null;
			yield return null;
			int cash = _session.Cash;
			Click(_root.Q<Button>(className: "load-send"));
			Assert.That(_session.Truck(0).Driving, Is.True);
			Assert.That(_session.StockLeft(0, 0), Is.EqualTo(12));
			while (_session.Truck(0).Driving)
				_session.Advance();

			Assert.That(_session.Cash, Is.EqualTo(cash - plan.Quote.Cost + plan.Quote.Payout));
			_screen.Refresh();
			Assert.That(_root.Query<Label>(className: "toast-text").ToList().Exists(toast => toast.text.StartsWith("Sold 6 pallets in Foxbridge")), Is.True);
		}

		[UnityTest]
		public IEnumerator LoadingPageAddsOrdersAndRemovesStops()
		{
			_screen.ShowTab(3);
			_screen.ShowTown(2);
			yield return null;
			yield return null;

			VisualElement row = _root.Q("load-imports");
			Button more = row.Query<Button>(className: "load-step").AtIndex(1);
			Click(more);
			yield return null;
			yield return null;
			Click(more);
			yield return null;
			yield return null;
			Assert.That(row.Q<Label>(className: "load-amount").text, Is.EqualTo("2"));
			Click(_root.Q<Button>(className: "load-add"));
			_screen.ShowTown(5);
			yield return null;
			yield return null;
			Assert.That(row.Q<Label>(className: "load-amount").text, Is.EqualTo("0"), "Each stop has its own load.");
			Click(row.Q<Button>(className: "load-fill"));
			yield return null;
			yield return null;
			Assert.That(Chips(), Is.EqualTo(new[] { "1. Ridge Junction|Free after: 2", "2. Saltmere|Free after: 6" }));

			// Move Saltmere first.
			Click(_root.Query<Button>(className: "load-edit-btn").AtIndex(0));
			yield return null;
			yield return null;
			Assert.That(Chips(), Is.EqualTo(new[] { "1. Saltmere|Free after: 4", "2. Ridge Junction|Free after: 6" }));
			Click(_root.Query<Button>(className: "load-edit-btn").AtIndex(1));
			yield return null;
			yield return null;
			Click(_root.Q<Button>(className: "load-add"));
			Assert.That(Chips().Count, Is.EqualTo(3));
			yield return null;
			yield return null;
			Click(_root.Query<Button>(className: "load-edit-btn").AtIndex(2));
			Assert.That(Chips(), Is.EqualTo(new[] { "1. Ridge Junction|Free after: 2", "2. Saltmere|Free after: 6" }));

			yield return null;
			yield return null;
			Click(_root.Q<Button>(className: "load-send"));
			Assert.That(_session.Truck(0).RemainingStops(), Is.EqualTo(new[] { 2, 5 }));
			Assert.That(_session.StockLeft(0, 0), Is.EqualTo(12));
			Assert.That(Chips().Count, Is.EqualTo(2));
			while (_session.Truck(0).Driving)
			{
				_session.Advance();
				_screen.Refresh();
			}

			Assert.That(_session.PalletsAboard(0), Is.Zero);
			Assert.That(Chips().Count, Is.EqualTo(1));
		}

		private List<string> Chips()
		{
			List<string> texts = new();
			foreach (Button chip in _root.Query<Button>(className: "load-chip").ToList())
			{
				if (chip.style.display != DisplayStyle.None)
					texts.Add(chip.Query<Label>().AtIndex(0).text + "|" + chip.Query<Label>().AtIndex(1).text);
			}

			return texts;
		}

		[UnityTest]
		public IEnumerator ShopShowsEveryTruckWithItsFigures()
		{
			_screen.OpenShop();
			yield return null;
			yield return null;

			List<VisualElement> cards = _root.Query(className: "shop-card").ToList();
			Assert.That(cards.Count, Is.EqualTo(Region.TruckTypes.Count));
			foreach (VisualElement card in cards)
				Assert.That(card.Q(className: "portraits").resolvedStyle.backgroundImage.texture, Is.Not.Null);

			Assert.That(cards[Region.BoxTruck].Q<Button>().enabledSelf, Is.False, "The box truck costs more than the starting cash.");
			Assert.That(cards[Region.Reefer].Q<Button>().enabledSelf, Is.True);
		}

		[UnityTest]
		public IEnumerator SaveRecoveryRequiresConfirmationBeforeStartingOver()
		{
			int retries = 0;
			int starts = 0;
			Action showRecovery = null;
			Action showConfirmation = null;
			showRecovery = () => DispatchScreen.ShowSaveRecovery(_root, "The company could not be loaded. The save was kept.",
				() => retries++, showConfirmation);
			showConfirmation = () => DispatchScreen.ShowNewCompanyConfirmation(_root, () => starts++, showRecovery);
			showRecovery();
			yield return null;
			yield return null;

			Click(FindButton("Retry"));
			Assert.That(retries, Is.EqualTo(1));
			Click(FindButton("Start a new company"));
			yield return null;
			yield return null;
			Assert.That(starts, Is.Zero);
			Assert.That(_root.Query<Label>().ToList().Exists(label => label.text.Contains("will not be deleted")), Is.True);

			Click(FindButton("Cancel"));
			yield return null;
			yield return null;
			Click(FindButton("Start a new company"));
			yield return null;
			yield return null;
			Click(FindButton("Move aside and start new"));
			Assert.That(starts, Is.EqualTo(1));
		}

		[UnityTest]
		public IEnumerator QuitSaveFailureOffersRetryAndExitActions()
		{
			int retries = 0;
			int exits = 0;
			_screen.ShowQuitSaveFailure(() => retries++, () => exits++);
			yield return null;
			yield return null;

			Click(FindButton("Retry"));
			Assert.That(retries, Is.EqualTo(1));

			_screen.ShowQuitSaveFailure(() => retries++, () => exits++);
			yield return null;
			yield return null;
			Click(FindButton("Exit without saving"));
			Assert.That(exits, Is.EqualTo(1));
		}

		[Test]
		public void AutomaticThemeIsDarkAtDuskAndNight()
		{
			Assert.That(DispatchTheme.IsDark(ThemeChoice.Automatic, DayPhase.Dawn), Is.False);
			Assert.That(DispatchTheme.IsDark(ThemeChoice.Automatic, DayPhase.Day), Is.False);
			Assert.That(DispatchTheme.IsDark(ThemeChoice.Automatic, DayPhase.Dusk), Is.True);
			Assert.That(DispatchTheme.IsDark(ThemeChoice.Automatic, DayPhase.Night), Is.True);
			Assert.That(DispatchTheme.IsDark(ThemeChoice.Light, DayPhase.Night), Is.False);
			Assert.That(DispatchTheme.IsDark(ThemeChoice.Dark, DayPhase.Day), Is.True);
		}

		private void CheckContrast(ThemeChoice theme, List<string> failures)
		{
			_root.Query<Label>().ForEach(label =>
			{
				if (string.IsNullOrEmpty(label.text) || !Visible(label) || InsideDisabled(label) || label.ClassListContains("cash-delta"))
					return;

				Color back = Background(label);
				Color text = Over(label.resolvedStyle.color, back);
				float contrast = Contrast(text, back);
				string line = $"{theme} {string.Join(".", label.GetClasses())} \"{label.text}\"";
				if (contrast < BodyContrast && !failures.Exists(failure => failure.StartsWith(line)))
					failures.Add($"{line} {contrast:0.00}");
			});
		}

		private void CheckIconContrast(ThemeChoice theme, List<string> failures, List<string> disabledContrasts)
		{
			_root.Query<VisualElement>(className: "icon").ForEach(icon =>
			{
				bool disabled = InsideDisabled(icon);
				if (disabled ? !Displayed(icon) : !Visible(icon))
					return;

				Color back = Background(icon);
				Color tint = Over(icon.resolvedStyle.unityBackgroundImageTintColor, back);
				float contrast = Contrast(tint, back);
				string line = $"{theme} icon {string.Join(".", icon.GetClasses())}";
				if (disabled)
				{
					disabledContrasts.Add($"{line} {contrast:0.00}");
					return;
				}

				if (contrast < IconContrast && !failures.Exists(failure => failure.StartsWith(line)))
					failures.Add($"{line} {contrast:0.00}");
			});

			_root.Query<Label>().ForEach(label =>
			{
				if (string.IsNullOrEmpty(label.text) || !InsideDisabled(label) || !Displayed(label))
					return;

				Color back = Background(label);
				Color text = Over(label.resolvedStyle.color, back);
				float contrast = Contrast(text, back);
				disabledContrasts.Add($"{theme} disabled text {string.Join(".", label.GetClasses())} {contrast:0.00}");
			});
		}

		private static bool Visible(VisualElement element)
		{
			// Visibility is inherited, so the element itself knows whether it is drawn.
			if (element.resolvedStyle.visibility == Visibility.Hidden)
				return false;

			for (VisualElement current = element; current != null; current = current.parent)
			{
				if (current.resolvedStyle.display == DisplayStyle.None || current.resolvedStyle.opacity < 1f)
					return false;
			}

			return true;
		}

		private static bool Displayed(VisualElement element)
		{
			for (VisualElement current = element; current != null; current = current.parent)
			{
				if (current.resolvedStyle.display == DisplayStyle.None || current.resolvedStyle.visibility == Visibility.Hidden)
					return false;
			}

			return true;
		}

		private static bool InsideDisabled(VisualElement element)
		{
			for (VisualElement current = element; current != null; current = current.parent)
			{
				if (current is Button button && !button.enabledSelf)
					return true;
			}

			return false;
		}

		private static Color Background(VisualElement element)
		{
			List<Color> layers = new();
			for (VisualElement current = element; current != null; current = current.parent)
			{
				Color color = current.resolvedStyle.backgroundColor;
				if (color.a > 0)
					layers.Add(color);

				if (color.a >= 1f)
					break;
			}

			// The map picture has no single color, so overlays are measured over a mid tone.
			Color result = new(.35f, .45f, .35f, 1f);
			for (int index = layers.Count - 1; index >= 0; index--)
				result = Over(layers[index], result);

			return result;
		}

		private static Color Over(Color top, Color bottom) => Color.Lerp(bottom, new Color(top.r, top.g, top.b, 1f), top.a);

		private static float Contrast(Color a, Color b)
		{
			float first = Luminance(a) + .05f;
			float second = Luminance(b) + .05f;
			return Mathf.Max(first, second) / Mathf.Min(first, second);
		}

		private static float Luminance(Color color)
		{
			Color linear = color.linear;
			return .2126f * linear.r + .7152f * linear.g + .0722f * linear.b;
		}

		private string Selected() => _root.Q(className: "town-selected").Q<Label>(className: "town-name").text;

		private DispatchSession CreateScreen(CompanySnapshot company)
		{
			_root.Clear();
			DispatchSession session = new(company);
			_screen = new DispatchScreen(_root, session, () => { }, _ => { });
			return session;
		}

		private static Vector2 VehiclePlacePixels(VisualElement vehicle, VisualElement ground)
		{
			Vector2 place = new(vehicle.style.left.value.value / 100f, vehicle.style.top.value.value / 100f);
			return Vector2.Scale(place, ground.worldBound.size);
		}

		private void AssertVehiclesSeparated(string message)
		{
			List<VisualElement> moving = _root.Q(className: "map")
				.Query<VisualElement>(className: "route-vehicle").ToList();
			moving.RemoveAll(vehicle => vehicle.resolvedStyle.display == DisplayStyle.None);
			Assert.That(moving.Count, Is.EqualTo(2));
			Assert.That(moving[0].worldBound.Overlaps(moving[1].worldBound), Is.False, message);
		}

		private Vector2 TagCenter(int town) => _root.Query<Button>(className: "town").AtIndex(town).worldBound.center;

		private void Send(EventType type, Vector2 position)
		{
			VisualElement map = _root.Q(className: "map");
			Event source = new() { type = type, mousePosition = position, button = 0 };
			using EventBase pointer = type switch
			{
				EventType.MouseDown => PointerDownEvent.GetPooled(source),
				EventType.MouseUp => PointerUpEvent.GetPooled(source),
				_ => PointerMoveEvent.GetPooled(source)
			};
			VisualElement target = type == EventType.MouseDown ? _root.panel.Pick(position) : map;
			pointer.target = target;
			target.SendEvent(pointer);
		}

		private void SendTouch(TouchPhase phase, int fingerId, Vector2 position)
		{
			Touch touch = new()
			{
				fingerId = fingerId,
				position = position,
				rawPosition = position,
				phase = phase
			};
			using EventBase pointer = phase switch
			{
				TouchPhase.Began => PointerDownEvent.GetPooled(touch),
				TouchPhase.Moved => PointerMoveEvent.GetPooled(touch),
				TouchPhase.Ended => PointerUpEvent.GetPooled(touch),
				TouchPhase.Canceled => PointerCancelEvent.GetPooled(touch),
				_ => throw new System.ArgumentOutOfRangeException(nameof(phase), phase, null)
			};
			VisualElement map = _root.Q(className: "map");
			pointer.target = map;
			map.SendEvent(pointer);
		}

		private void SendWheel(Vector2 position, float delta)
		{
			Event source = new() { type = EventType.ScrollWheel, mousePosition = position, delta = new Vector2(0f, delta) };
			using EventBase wheel = WheelEvent.GetPooled(source);
			VisualElement map = _root.Q(className: "map");
			wheel.target = map;
			map.SendEvent(wheel);
		}

		private static void AssertNoMapLabelOverlaps(VisualElement map, float zoom)
		{
			List<Label> names = map.Query<Label>(className: "town-name").ToList();
			List<Label> visibleNames = names.FindAll(label => IsVisibleOnMap(label, map));
			for (int first = 0; first < visibleNames.Count; first++)
			{
				for (int second = first + 1; second < visibleNames.Count; second++)
				{
					Assert.That(visibleNames[first].worldBound.Overlaps(visibleNames[second].worldBound), Is.False,
						$"Town labels '{visibleNames[first].text}' and '{visibleNames[second].text}' overlap at {zoom}x.");
				}
			}

			List<Label> alerts = map.Query<Label>(className: "town-badge").ToList();
			foreach (Label alert in alerts)
			{
				if (!IsVisibleOnMap(alert, map))
					continue;

				foreach (Label name in visibleNames)
					Assert.That(alert.worldBound.Overlaps(name.worldBound), Is.False,
						$"Alert '{alert.text}' overlaps town label '{name.text}' at {zoom}x.");
			}

			List<VisualElement> vehicles = map.Query<VisualElement>(className: "route-vehicle").ToList();
			foreach (VisualElement vehicle in vehicles)
			{
				if (vehicle.resolvedStyle.display == DisplayStyle.None || !map.worldBound.Overlaps(vehicle.worldBound))
					continue;

				foreach (Label name in visibleNames)
					Assert.That(vehicle.worldBound.Overlaps(name.worldBound), Is.False,
						$"A vehicle overlaps town label '{name.text}' at {zoom}x.");
			}
		}

		private static bool IsVisibleOnMap(VisualElement element, VisualElement map)
		{
			return element.resolvedStyle.display != DisplayStyle.None && element.resolvedStyle.visibility == Visibility.Visible &&
			       map.worldBound.Overlaps(element.worldBound);
		}

		private static void AssertMapCoversView(VisualElement map)
		{
			Rect viewBounds = map.worldBound;
			Rect mapBounds = map.Q(className: "map-ground").worldBound;
			Assert.That(mapBounds.xMin, Is.LessThanOrEqualTo(viewBounds.xMin + 1f));
			Assert.That(mapBounds.xMax, Is.GreaterThanOrEqualTo(viewBounds.xMax - 1f));
			Assert.That(mapBounds.yMin, Is.LessThanOrEqualTo(viewBounds.yMin + 1f));
			Assert.That(mapBounds.yMax, Is.GreaterThanOrEqualTo(viewBounds.yMax - 1f));
		}

		private Button FindButton(string text)
		{
			Button button = _root.Query<Button>().ToList().Find(candidate => candidate.text == text);
			Assert.That(button, Is.Not.Null, $"Button '{text}' should be visible.");
			return button;
		}

		private static void Click(Button button)
		{
			Vector2 position = button.worldBound.center;
			Event mouseDown = new() { type = EventType.MouseDown, mousePosition = position, button = 0 };
			using EventBase pointerDown = PointerDownEvent.GetPooled(mouseDown);
			pointerDown.target = button;
			button.SendEvent(pointerDown);

			Event mouseUp = new() { type = EventType.MouseUp, mousePosition = position, button = 0 };
			using EventBase pointerUp = PointerUpEvent.GetPooled(mouseUp);
			pointerUp.target = button;
			button.SendEvent(pointerUp);
		}
	}
}
#endif
