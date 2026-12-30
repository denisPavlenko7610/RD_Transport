using System;
using RDTransport.Application;
using RDTransport.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace RDTransport.UI
{
	internal sealed class DispatchTopBar : VisualElement
	{
		private static readonly string[] SpeedIcons = { "pause", "play", "fast-forward" };
		private static readonly string[] SpeedLabels = { "", "1×", "2×" };
		private static readonly string[] SpeedTips = { "Pause", "Normal speed", "Double speed" };

		private static readonly string[] ThemeIcons = { "theme-auto", "sun", "moon" };
		private static readonly string[] ThemeTips = { "Theme: automatic", "Theme: light", "Theme: dark" };

		private readonly DispatchSession _session;
		private readonly Label _cash;
		private readonly Button _prepaid;
		private readonly Label _time;
		private readonly Label _delta;
		private readonly VisualElement _cashChip;
		private readonly Label _saveText;
		private readonly VisualElement _saveIcon;
		private readonly VisualElement _saveState;
		private readonly Button _themeButton;
		private readonly VisualElement _themeIcon;
		private ThemeChoice _theme;
		private readonly Button[] _speed = new Button[3];
		private int _lastCash;

		internal DispatchTopBar(DispatchSession session, Action save, Action<int> setSpeed, ThemeChoice theme, Action<ThemeChoice> setTheme, Action sendPrepaid)
		{
			_session = session;
			_lastCash = session.Cash;
			AddToClassList("topbar");

			VisualElement brand = Ui.Div(this, "brand");
			VisualElement mark = Ui.Div(brand, "brand-mark");
			Ui.Icon(mark, "truck", "brand-icon");
			VisualElement names = Ui.Div(brand, "brand-names");
			Ui.Text(names, "RD TRANSPORT", "brand-name");
			Ui.Text(names, "Coastal freight dispatch", "brand-sub");

			Ui.Div(this, "grow");

			_prepaid = Ui.Btn(this, "btn-ghost", sendPrepaid);
			_prepaid.name = "prepaid-delivery";

			_cashChip = Chip(this, "coins", "CASH", "chip-cash", out _cash);
			_delta = Ui.Text(null, "", "cash-delta");
			Chip(this, "clock", "TIME", "chip-time", out _time);

			VisualElement speed = Ui.Div(this, "seg");
			for (int index = 0; index < _speed.Length; index++)
			{
				int value = index;
				Button button = Ui.Btn(speed, "seg-btn", () =>
				{
					setSpeed(value);
					Select(value);
				});
				button.tooltip = SpeedTips[index];
				Ui.Icon(button, SpeedIcons[index], "seg-icon");
				if (SpeedLabels[index].Length > 0)
					Ui.Text(button, SpeedLabels[index], "seg-text");

				_speed[index] = button;
			}

			Select(1);

			_saveState = Ui.Div(this, "save-state");
			_saveIcon = Ui.Icon(_saveState, "circle-check", "save-icon");
			_saveText = Ui.Text(_saveState, "", "save-text");
			_themeButton = Ui.Btn(this, "btn-ghost theme-btn", () => setTheme((ThemeChoice)(((int)_theme + 1) % ThemeIcons.Length)));
			_themeIcon = Ui.Icon(_themeButton, ThemeIcons[0]);
			ShowTheme(theme);
			Button saveButton = Ui.Btn(this, "btn-ghost save-btn", save);
			saveButton.tooltip = "Save now";
			Ui.Icon(saveButton, "save", "save-btn-icon");
			Ui.Text(saveButton, "Save", "save-btn-text");
			Refresh();
		}

		internal void Refresh()
		{
						(int truck, DispatchQuote quote) = _session.PrepaidDelivery();
			Ui.Show(_prepaid, quote != null);
			if (quote != null)
			{
				_prepaid.text = $"Prepaid delivery ? ${quote.Payout}";
				_prepaid.tooltip = $"{Region.TruckTypes[_session.Truck(truck).type].Name} to {Region.Towns[quote.Stop].Name} ? road cost covered";
			}

			int cash = _session.Cash;
			_cash.text = $"${cash:N0}";
			_time.text = DispatchScreen.TimeText(_session.Tick);
			if (cash != _lastCash)
				Float(cash - _lastCash);

			_lastCash = cash;
		}

		internal void ShowTheme(ThemeChoice theme)
		{
			_theme = theme;
			_themeButton.tooltip = ThemeTips[(int)theme];
			Ui.SetIcon(_themeIcon, ThemeIcons[(int)theme]);
		}

		internal void SetSaveStatus(string status)
		{
			bool failed = status.StartsWith("Save failed", StringComparison.Ordinal);
			bool saving = status.StartsWith("Saving", StringComparison.Ordinal);
			_saveText.text = status;
			Ui.SetIcon(_saveIcon, failed ? "warning" : saving ? "refresh-cw" : "circle-check");
			Ui.Tone(_saveState, failed ? "bad" : saving ? "warn" : "good");
		}

		private void Select(int value)
		{
			for (int index = 0; index < _speed.Length; index++)
				_speed[index].EnableInClassList("selected", index == value);
		}

		private static VisualElement Chip(VisualElement parent, string icon, string title, string classes, out Label value)
		{
			VisualElement chip = Ui.Div(parent, "chip " + classes);
			Ui.Icon(chip, icon, "chip-icon");
			VisualElement text = Ui.Div(chip, "chip-text");
			Ui.Text(text, title, "chip-label");
			value = Ui.Text(text, "", "chip-value");
			return chip;
		}

		private void Float(int change)
		{
			// The floating label lives on the shell so it paints above the map, which follows the bar in tree order.
			VisualElement host = parent;
			if (host == null)
				return;

			if (_delta.parent != host)
				host.Add(_delta);

			Rect chip = host.WorldToLocal(_cashChip.worldBound);
			_delta.style.left = chip.x + chip.width * .5f - 28f;
			_delta.style.top = chip.yMax - 6f;
			_delta.text = change > 0 ? $"+${change:N0}" : $"-${-change:N0}";
			_delta.EnableInClassList("delta-gain", change > 0);
			_delta.EnableInClassList("delta-spend", change < 0);
			_delta.RemoveFromClassList("delta-go");
			Ui.Show(_delta, true);
			_delta.schedule.Execute(() => _delta.AddToClassList("delta-go")).StartingIn(30);
			_delta.schedule.Execute(() => Ui.Show(_delta, false)).StartingIn(1800);
		}
	}
}
