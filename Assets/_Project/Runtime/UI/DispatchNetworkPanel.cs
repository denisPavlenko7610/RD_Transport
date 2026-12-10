using System;
using RDTransport.Application;
using RDTransport.Core;
using UnityEngine.UIElements;

namespace RDTransport.UI
{
	/// <summary>Depot storage and the regular line controls for the selected town and vehicle.</summary>
	internal sealed class DispatchNetworkPanel : ScrollView
	{
		private static readonly int[] Intervals = { 5, 10, 15, 20, 30, 45, 60 };

		private readonly DispatchSession _session;
		private readonly Action _changed;
		private readonly DispatchToasts _toasts;
		private readonly Label _depotTitle;
		private readonly Label _depotNote;
		private readonly VisualElement _stock;
		private readonly Label _dryText;
		private readonly ProgressBar _dryBar;
		private readonly VisualElement _coldRow;
		private readonly Label _coldText;
		private readonly ProgressBar _coldBar;
		private readonly Button _open;
		private readonly Button _installCold;
		private readonly Label _lineTitle;
		private readonly Label _linePill;
		private readonly Label _lineText;
		private readonly VisualElement _setup;
		private readonly Label _intervalText;
		private readonly Button _earlier;
		private readonly Button _later;
		private readonly Button _allowEmpty;
		private readonly Button _manage;
		private readonly Label _manageText;
		private readonly VisualElement _manageIcon;
		private int _town;
		private int _truck;
		private int _interval = 2;
		private bool _empty;

		internal DispatchNetworkPanel(DispatchSession session, Action changed, DispatchToasts toasts)
		{
			_session = session;
			_changed = changed;
			_toasts = toasts;
			horizontalScrollerVisibility = ScrollerVisibility.Hidden;
			AddToClassList("page-scroll");

			VisualElement depot = Ui.Div(this, "card");
			VisualElement depotHead = Ui.Div(depot, "card-head");
			Ui.Icon(depotHead, "warehouse", "card-icon");
			_depotTitle = Ui.Text(depotHead, "", "card-title");
			_depotNote = Ui.Text(depot, "", "card-note");

			_stock = Ui.Div(depot, "stock");
			VisualElement dry = Ui.Div(_stock, "stock-row");
			VisualElement dryHead = Ui.Div(dry, "stock-head");
			Ui.Icon(dryHead, "boxes", "stock-icon");
			Ui.Text(dryHead, "Dry storage", "stock-name");
			_dryText = Ui.Text(dryHead, "", "stock-value");
			_dryBar = new ProgressBar("stock-bar");
			dry.Add(_dryBar);

			_coldRow = Ui.Div(_stock, "stock-row stock-cold");
			VisualElement coldHead = Ui.Div(_coldRow, "stock-head");
			Ui.Icon(coldHead, "snowflake", "stock-icon");
			Ui.Text(coldHead, "Cold storage", "stock-name");
			_coldText = Ui.Text(coldHead, "", "stock-value");
			_coldBar = new ProgressBar("stock-bar");
			_coldRow.Add(_coldBar);

			_open = Ui.Btn(depot, "btn-primary", () =>
			{
				if (_session.OpenRidge())
				{
					_toasts.Show("warehouse", "Ridge Junction depot opened", "good");
					_changed();
				}
			});
			Ui.Icon(_open, "warehouse", "btn-icon");
			Ui.Text(_open, $"Open depot · ${DispatchSession.DepotPrice}", "btn-text");

			_installCold = Ui.Btn(depot, "btn-secondary", () =>
			{
				if (_session.InstallColdStorage(_town))
				{
					_toasts.Show("snowflake", "Cold storage installed", "cold");
					_changed();
				}
			});
			Ui.Icon(_installCold, "snowflake", "btn-icon");
			Ui.Text(_installCold, $"Install cold storage · ${DispatchSession.ColdStoragePrice}", "btn-text");

			VisualElement line = Ui.Div(this, "card");
			VisualElement lineHead = Ui.Div(line, "card-head");
			Ui.Icon(lineHead, "repeat", "card-icon");
			_lineTitle = Ui.Text(lineHead, "Regular line", "card-title");
			_linePill = Ui.Text(lineHead, "", "pill");
			_lineText = Ui.Text(line, "", "card-note");

			_setup = Ui.Div(line, "line-setup");
			VisualElement stepper = Ui.Div(_setup, "stepper");
			_earlier = Ui.Btn(stepper, "btn-icon-only", () => Step(-1));
			Ui.Icon(_earlier, "chevron-left", "btn-icon");
			VisualElement intervalBox = Ui.Div(stepper, "stepper-value");
			intervalBox.pickingMode = PickingMode.Ignore;
			Ui.Text(intervalBox, "DEPARTS", "stepper-label");
			_intervalText = Ui.Text(intervalBox, "", "stepper-text");
			_later = Ui.Btn(stepper, "btn-icon-only", () => Step(1));
			Ui.Icon(_later, "chevron-right", "btn-icon");

			_allowEmpty = Ui.Btn(_setup, "check-row", () =>
			{
				_empty = !_empty;
				_allowEmpty.EnableInClassList("checked", _empty);
			});
			Ui.Div(_allowEmpty, "check-box").pickingMode = PickingMode.Ignore;
			Ui.Icon(_allowEmpty.Q(className: "check-box"), "check", "check-mark");
			Ui.Text(_allowEmpty, "Allow empty departures", "check-text");

			_manage = Ui.Btn(line, "btn-primary", ManageLine);
			_manageIcon = Ui.Icon(_manage, "play", "btn-icon");
			_manageText = Ui.Text(_manage, "", "btn-text");
			ShowInterval();
		}

		internal void Refresh(int town, int truck)
		{
			_town = town;
			_truck = truck;
			string name = Region.Towns[town].Name;
			bool depotOpen = _session.HasDepot(town);
			Ui.Show(_stock, depotOpen);
			Ui.Show(_depotNote, !depotOpen);

			if (depotOpen)
			{
				_depotTitle.text = $"Depot · {name}";
				bool cold = _session.HasColdStorage(town);
				SetStock(_dryText, _dryBar, town, CargoClass.Dry);
				Ui.Show(_coldRow, true);
				if (cold)
					SetStock(_coldText, _coldBar, town, CargoClass.Chilled);
				else
				{
					_coldText.text = "Not installed";
					_coldBar.Set(0);
				}
			}
			else if (town == DispatchSession.Ridge)
			{
				_depotTitle.text = $"{name} · depot site";
				_depotNote.text = _session.CanOpenRidge
					? "A depot here lets freight transfer between the coast and the inland towns."
					: $"Complete a delivery and have ${DispatchSession.DepotPrice} to open this depot.";
			}
			else
			{
				_depotTitle.text = "Depots";
				_depotNote.text = _session.RidgeOpen
					? "Depots operate in Alder Quay and Ridge Junction. Select one to see its storage."
					: "Your second depot opens in Ridge Junction. Select that town to continue.";
			}

			Ui.Show(_open, town == DispatchSession.Ridge && !depotOpen);
			_open.SetEnabled(_session.CanOpenRidge);
			Ui.Show(_installCold, depotOpen && !_session.HasColdStorage(town));
			_installCold.SetEnabled(_session.CanInstallColdStorage(town));

			TruckSnapshot vehicle = _session.Truck(truck);
			LineSnapshot active = vehicle.Line;
			bool setup = active == null;
			Ui.Show(_setup, setup);
			Ui.SetIcon(_manageIcon, setup ? "play" : "x");
			_manageText.text = setup ? "Start regular line" : "Stop regular line";
			_manage.EnableInClassList("btn-primary", setup);
			_manage.EnableInClassList("btn-danger", !setup);
			_manage.SetEnabled(!setup || (!vehicle.Driving && town != vehicle.town && _session.Tick < DispatchSession.MaxTick));
			_lineTitle.text = $"Regular line · {Region.TruckTypes[vehicle.type].Name}";

			if (setup)
			{
				Ui.Show(_linePill, false);
				_lineText.text = vehicle.Driving
					? "Available when the selected vehicle arrives."
					: $"{Region.Towns[vehicle.town].Name} to {name}. Select another town on the map for the opposite stop.";
				return;
			}

			Ui.Show(_linePill, true);
			(DispatchQuote quote, int loads, LineStatus status) = _session.PreviewLine(truck);
			string route = $"{Region.Towns[active.first].Name} / {Region.Towns[active.second].Name}";
			string timing = $"Every {active.interval} min · next {DispatchScreen.TimeText(active.nextDeparture)}";
			if (status == LineStatus.Departed)
			{
				string direction = vehicle.town == active.second ? "Backhaul" : "Outbound";
				_linePill.text = "Departing";
				Ui.Tone(_linePill, "good");
				_lineText.text = $"{route}\n{timing}\n{direction}: {loads} loads · ETA {DispatchScreen.TimeText(quote.Arrival)}\nCost ${quote.Cost} · payout ${quote.Payout} · margin ${quote.Payout - quote.Cost}";
			}
			else
			{
				_linePill.text = "Waiting";
				Ui.Tone(_linePill, "warn");
				_lineText.text = $"{route}\n{timing}\n{StatusText(status)}";
			}
		}

		private void SetStock(Label text, ProgressBar bar, int town, CargoClass cargo)
		{
			(int stored, int inbound) = _session.DepotStock(town, cargo);
			int capacity = Math.Max(1, _session.StorageCapacity(town, cargo));
			text.text = $"{stored} + {inbound} inbound / {capacity}";
			bar.Set(stored / (float)capacity, (stored + inbound) / (float)capacity);
		}

		private void Step(int direction)
		{
			_interval = Math.Clamp(_interval + direction, 0, Intervals.Length - 1);
			ShowInterval();
		}

		private void ShowInterval()
		{
			_intervalText.text = $"Every {Intervals[_interval]} min";
			_earlier.SetEnabled(_interval > 0);
			_later.SetEnabled(_interval < Intervals.Length - 1);
		}

		private void ManageLine()
		{
			bool starting = _session.Truck(_truck).Line == null;
			bool changed = starting
				? _session.StartLine(_truck, _town, Intervals[_interval], _empty)
				: _session.StopLine(_truck);
			if (!changed)
				return;

			_toasts.Show(starting ? "repeat" : "x", starting ? "Regular line started" : "Regular line stopped", starting ? "good" : "info");
			_changed();
		}

		private static string StatusText(LineStatus status) => status switch
		{
			LineStatus.TruckBusy => "Vehicle en route",
			LineStatus.NoFreight => "Will hold for eligible accepted freight",
			LineStatus.NoCash => "Will hold for operating cash",
			LineStatus.ClockLimit => "Clock limit reached",
			LineStatus.ReeferRequired => "Will hold: waiting cargo needs a reefer",
			LineStatus.ColdStorageFull => "Will hold: the destination lacks free cold storage",
			_ => "Waiting for departure"
		};
	}
}
