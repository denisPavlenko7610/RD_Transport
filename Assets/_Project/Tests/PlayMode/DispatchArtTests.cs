#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using RDTransport.Application;
using RDTransport.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace RDTransport.Tests
{
	public sealed class DispatchArtTests
	{
		[UnityTest]
		public IEnumerator DispatchScreenResolvesLandmarkCargoVehicleAndIconTextures()
		{
			GameObject screen = new("Dispatch art test");
			PanelSettings settings = ScriptableObject.CreateInstance<PanelSettings>();
			try
			{
				screen.SetActive(false);
				settings.themeStyleSheet = Resources.Load<ThemeStyleSheet>("DispatchTheme");
				UIDocument document = screen.AddComponent<UIDocument>();
				document.panelSettings = settings;
				screen.SetActive(true);

				VisualElement root = document.rootVisualElement;
				root.AddToClassList("dispatch");
				root.styleSheets.Add(AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/_Project/UI/Dispatch.uss"));

				DispatchSession session = new(DispatchSession.NewCompany());
				Assert.That(session.Accept(0), Is.True);
				Assert.That(session.Dispatch(0, 0), Is.True);
				DispatchScreen view = new(root, session, () => { }, _ => { });
				view.DrawVehicles(0.5f);
				yield return null;
				yield return null;

				AssertTexture(root.Q(className: "slate-roof-nw"));
				AssertTexture(root.Q(className: "crate"));
				AssertTexture(root.Q(className: "pine"));
				VisualElement van = root.Q(className: "route-vehicle");
				Assert.That(van.resolvedStyle.display, Is.EqualTo(DisplayStyle.Flex));
				AssertTexture(van.Q(className: "vehicle-0"));
				Assert.That(root.Q(className: "i-truck").resolvedStyle.backgroundImage.texture, Is.Not.Null);
				Assert.That(root.Q(className: "i-coins").resolvedStyle.backgroundImage.texture, Is.Not.Null);
			}
			finally
			{
				Object.Destroy(screen);
				Object.Destroy(settings);
			}
		}

		private static void AssertTexture(VisualElement element)
		{
			Assert.That(element, Is.Not.Null);
			Texture2D texture = element.resolvedStyle.backgroundImage.texture;
			Assert.That(texture, Is.Not.Null);
			Assert.That(texture.filterMode, Is.EqualTo(FilterMode.Point));
		}
	}
}
#endif
