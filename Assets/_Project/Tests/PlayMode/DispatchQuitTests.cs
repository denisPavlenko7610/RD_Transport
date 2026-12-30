#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using RDTransport.Application;
using RDTransport.Bootstrap;
using RDTransport.Infrastructure;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace RDTransport.Tests
{
	public sealed class DispatchQuitTests
	{
		private GameObject _host;
		private RenderTexture _target;
		private string _blockedPath;

		[UnityTearDown]
		public IEnumerator TearDown()
		{
			if (_host != null)
			{
				Object.Destroy(_host);
				yield return null;
			}

			if (_target != null)
			{
				_target.Release();
				Object.Destroy(_target);
			}

			if (File.Exists(_blockedPath))
				File.Delete(_blockedPath);
		}

		[UnityTest]
		public IEnumerator FailedQuitSaveAllowsLeavingWithoutLatestChangesAfterOneConfirmation()
		{
			_blockedPath = Path.Combine(Path.GetTempPath(), "RDTransport-blocked-" + Guid.NewGuid().ToString("N"));
			File.WriteAllText(_blockedPath, "not a directory");
			LogAssert.Expect(LogType.Warning, new Regex("(?s).*Company save failed.*IOException.*"));

			_target = new RenderTexture(1280, 720, 24);
			_host = new GameObject("Dispatch quit test");
			DispatchBootstrap bootstrap = _host.AddComponent<DispatchBootstrap>();
			SetField(bootstrap, "_save", new CompanySave(_blockedPath));
			ReadField<SimulationClock>(bootstrap, "_clock").Speed = 0;

			for (int frame = 0; frame < 300 && !ReadField<bool>(bootstrap, "_ready"); frame++)
				yield return null;

			Assert.That(ReadField<bool>(bootstrap, "_ready"), Is.True, "The company should load before testing quit.");
			while (ReadField<bool>(bootstrap, "_writing"))
				yield return null;

			UIDocument document = _host.GetComponentInChildren<UIDocument>();
			document.panelSettings.targetTexture = _target;
			VisualElement root = document.rootVisualElement;
			root.styleSheets.Add(AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/_Project/UI/Dispatch.uss"));
			yield return null;
			yield return null;
			LogAssert.Expect(LogType.Warning, new Regex("(?s).*Company save failed.*IOException.*"));
			Assert.That(InvokePrivate<bool>(bootstrap, "OnWantsToQuit"), Is.False);

			Button leave = null;
			for (int frame = 0; frame < 120 && leave == null; frame++)
			{
				yield return null;
				leave = FindButton(root, "Exit without saving");
			}

			Assert.That(leave, Is.Not.Null, "A failed quit save should offer an exit without saving.");
			Assert.That(FindButton(root, "Retry"), Is.Not.Null, "A failed quit save should also offer a retry.");
			Click(leave);
			for (int frame = 0; frame < 120 && !ReadField<bool>(bootstrap, "_quitAllowed"); frame++)
				yield return null;

			Assert.That(ReadField<bool>(bootstrap, "_quitAllowed"), Is.True,
				"Leaving without saving should allow the application to quit.");
			Assert.That(InvokePrivate<bool>(bootstrap, "OnWantsToQuit"), Is.True,
				"One confirmation should let the app finish quitting despite the failed save.");
		}

		private static void SetField(object target, string name, object value)
		{
			FieldInfo field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
			Assert.That(field, Is.Not.Null, $"Field '{name}' should exist.");
			field.SetValue(target, value);
		}

		private static T ReadField<T>(object target, string name)
		{
			FieldInfo field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
			Assert.That(field, Is.Not.Null, $"Field '{name}' should exist.");
			return (T)field.GetValue(target);
		}

		private static T InvokePrivate<T>(object target, string name)
		{
			MethodInfo method = target.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic);
			Assert.That(method, Is.Not.Null, $"Method '{name}' should exist.");
			return (T)method.Invoke(target, null);
		}

		private static Button FindButton(VisualElement root, string text)
		{
			return root.Query<Button>().ToList().Find(candidate => candidate.text == text);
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