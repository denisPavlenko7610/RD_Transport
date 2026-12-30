#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using RD.Foundation;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace RDTransport.Tests
{
	public sealed class SafeAreaPaddingTests
	{
		private GameObject _host;
		private PanelSettings _settings;
		private VisualElement _root;
		private Rect _safeArea;
		private SafeAreaPadding _padding;

		[UnitySetUp]
		public IEnumerator SetUp()
		{
			_settings = ScriptableObject.CreateInstance<PanelSettings>();
			_settings.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(
				"Assets/_Project/UI/Resources/DispatchTheme.tss");
			_settings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
			_settings.referenceResolution = new Vector2Int(1280, 720);
			_host = new GameObject("Safe area test");
			_host.SetActive(false);
			UIDocument document = _host.AddComponent<UIDocument>();
			document.panelSettings = _settings;
			_host.SetActive(true);
			_root = document.rootVisualElement;
			_root.style.flexGrow = 1f;
			_safeArea = new Rect(0f, 0f, Screen.width, Screen.height);
			_padding = new SafeAreaPadding(_root, () => _safeArea);

			for (int frame = 0; frame < 5 && (_root.panel == null || _root.panel.visualTree.layout.width <= 0f); frame++)
				yield return null;
		}

		[TearDown]
		public void TearDown()
		{
			_padding?.Dispose();
			Object.DestroyImmediate(_host);
			Object.DestroyImmediate(_settings);
		}

		[UnityTest]
		public IEnumerator RootPaddingTracksCornerCutoutsInBothLandscapeRotations()
		{
			Assert.That(_root.panel, Is.Not.Null);
			Assert.That(_root.panel.visualTree.layout.width, Is.GreaterThan(0f));
			Assert.That(Screen.width, Is.GreaterThan(72));
			Assert.That(Screen.height, Is.GreaterThan(48));

			for (int rotation = 0; rotation < 2; rotation++)
			{
				for (int corner = 0; corner < 4; corner++)
				{
					bool left = (corner & 1) == 0;
					bool bottom = (corner & 2) == 0;
					if (rotation == 1)
					{
						left = !left;
						bottom = !bottom;
					}

					float insetX = 36f;
					float insetY = 24f;
					float leftInset = left ? insetX : 0f;
					float rightInset = left ? 0f : insetX;
					float bottomInset = bottom ? insetY : 0f;
					float topInset = bottom ? 0f : insetY;
					_safeArea = new Rect(leftInset, bottomInset,
						Screen.width - leftInset - rightInset, Screen.height - bottomInset - topInset);
					yield return new WaitForSecondsRealtime(.3f);
					yield return null;

					(float expectedLeft, float expectedTop, float expectedRight, float expectedBottom) =
						SafeAreaPadding.CalculateInsets(_root.panel, _root.panel.visualTree.layout.size, _safeArea, Screen.height);
					IResolvedStyle style = _root.resolvedStyle;
					string context = $"Landscape rotation {rotation}, corner {corner}";

					Assert.That(style.paddingLeft, Is.EqualTo(expectedLeft).Within(1f), context);
					Assert.That(style.paddingTop, Is.EqualTo(expectedTop).Within(1f), context);
					Assert.That(style.paddingRight, Is.EqualTo(expectedRight).Within(1f), context);
					Assert.That(style.paddingBottom, Is.EqualTo(expectedBottom).Within(1f), context);
					Assert.That(left ? style.paddingLeft : style.paddingRight, Is.GreaterThan(0f), context);
					Assert.That(bottom ? style.paddingBottom : style.paddingTop, Is.GreaterThan(0f), context);
				}
			}

			yield break;
		}
	}
}
#endif