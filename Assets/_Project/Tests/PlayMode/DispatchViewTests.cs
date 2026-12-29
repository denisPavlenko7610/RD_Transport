#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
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
		public IEnumerator ThemeSwitchKeepsBodyTextReadableOnEveryPage()
		{
			_session.Accept(0);
			_session.Accept(12);
			List<string> failures = new();
			Color light = default;
			foreach (ThemeChoice theme in new[] { ThemeChoice.Light, ThemeChoice.Dark })
			{
				_screen.SetTheme(theme);
				for (int page = 0; page < 3; page++)
				{
					_screen.ShowTab(page);
					foreach (int order in new[] { 0, 1, 12 })
					{
						_screen.ShowOrder(order);

						// Color transitions take up to 0.35 seconds.
						yield return new WaitForSecondsRealtime(.4f);
						CheckContrast(theme, failures);
					}
				}

				_screen.OpenShop();
				yield return new WaitForSecondsRealtime(.4f);
				CheckContrast(theme, failures);
				_screen.CloseShop();
				Color paper = _root.Q(className: "side").resolvedStyle.backgroundColor;
				if (theme == ThemeChoice.Light)
					light = paper;
				else
					Assert.That(paper, Is.Not.EqualTo(light));
			}

			Assert.That(failures, Is.Empty, string.Join("\n", failures));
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

		private static bool Visible(VisualElement element)
		{
			for (VisualElement current = element; current != null; current = current.parent)
			{
				if (current.resolvedStyle.display == DisplayStyle.None || current.resolvedStyle.opacity < 1f)
					return false;
			}

			return true;
		}

		private static bool InsideDisabled(VisualElement element) => !element.enabledInHierarchy;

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
	}
}
#endif
