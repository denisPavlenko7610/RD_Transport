using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace RDTransport.UI
{
	internal static class Ui
	{
		internal static VisualElement Div(VisualElement parent, string classes = null)
		{
			VisualElement element = new();
			Style(element, classes);
			parent?.Add(element);
			return element;
		}

		internal static Label Text(VisualElement parent, string text, string classes = null)
		{
			Label label = new(text) { pickingMode = PickingMode.Ignore };
			label.AddToClassList("lbl");
			Style(label, classes);
			parent?.Add(label);
			return label;
		}

		internal static Button Btn(VisualElement parent, string classes, Action action)
		{
			Button button = new(action);
			button.AddToClassList("btn");
			Style(button, classes);
			parent?.Add(button);
			return button;
		}

		internal static VisualElement Icon(VisualElement parent, string name, string classes = null)
		{
			VisualElement icon = new() { pickingMode = PickingMode.Ignore };
			icon.AddToClassList("icon");
			Style(icon, classes);
			SetIcon(icon, name);
			parent?.Add(icon);
			return icon;
		}

		internal static void SetIcon(VisualElement icon, string name)
		{
			if (icon.userData is string previous)
				icon.RemoveFromClassList("i-" + previous);

			icon.AddToClassList("i-" + name);
			icon.userData = name;
		}

		internal static void Show(VisualElement element, bool visible)
		{
			element.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
		}

		internal static void Style(VisualElement element, string classes)
		{
			if (string.IsNullOrEmpty(classes))
				return;

			foreach (string name in classes.Split(' '))
			{
				if (name.Length > 0)
					element.AddToClassList(name);
			}
		}

		/// <summary>Swaps the tone class (good, warn, bad, cold, info) that drives colour in USS.</summary>
		internal static void Tone(VisualElement element, string tone)
		{
			foreach (string name in Tones)
				element.EnableInClassList("tone-" + name, name == tone);
		}

		private static readonly string[] Tones = { "good", "warn", "bad", "cold", "info", "accent" };
	}

	/// <summary>A flat progress bar with an optional lighter "reserved" segment behind the fill.</summary>
	internal sealed class ProgressBar : VisualElement
	{
		private readonly VisualElement _ghost;
		private readonly VisualElement _fill;

		internal ProgressBar(string classes = null)
		{
			AddToClassList("progress");
			Ui.Style(this, classes);
			pickingMode = PickingMode.Ignore;
			_ghost = Ui.Div(this, "progress-ghost");
			_fill = Ui.Div(this, "progress-fill");
			_ghost.pickingMode = PickingMode.Ignore;
			_fill.pickingMode = PickingMode.Ignore;
		}

		internal void Set(float fill, float ghost = 0)
		{
			_fill.style.width = Length.Percent(Mathf.Clamp01(fill) * 100f);
			_ghost.style.width = Length.Percent(Mathf.Clamp01(Mathf.Max(fill, ghost)) * 100f);
		}
	}

	internal sealed class DispatchToasts : VisualElement
	{
		private const int Limit = 3;

		internal DispatchToasts()
		{
			AddToClassList("toasts");
			pickingMode = PickingMode.Ignore;
		}

		internal void Show(string icon, string text, string tone = "info")
		{
			while (childCount >= Limit)
				ElementAt(0).RemoveFromHierarchy();

			VisualElement toast = new() { pickingMode = PickingMode.Ignore };
			toast.AddToClassList("toast");
			Ui.Tone(toast, tone);
			Ui.Icon(toast, icon, "toast-icon");
			Ui.Text(toast, text, "toast-text");
			Add(toast);

			toast.schedule.Execute(() => toast.AddToClassList("toast-in")).StartingIn(30);
			toast.schedule.Execute(() => toast.RemoveFromClassList("toast-in")).StartingIn(3200);
			toast.schedule.Execute(() => toast.RemoveFromHierarchy()).StartingIn(3800);
		}
	}
}
