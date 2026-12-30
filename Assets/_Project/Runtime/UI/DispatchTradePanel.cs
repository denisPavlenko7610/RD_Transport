using System;
using System.Collections.Generic;
using RDTransport.Application;
using RDTransport.Core;
using UnityEngine.UIElements;

namespace RDTransport.UI
{
	/// <summary>The loading page: goods of the vehicle's town, its free slots, the destination, and the trip result.</summary>
	internal sealed class DispatchTradePanel : VisualElement
	{
		private readonly DispatchSession _session;
		private readonly Action _changed;
		private readonly DispatchToasts _toasts;
		private readonly Dictionary<int, int> _load = new();
		private readonly Label _title;
		private readonly Label _place;
		private readonly Label _slots;
		private readonly Label _free;
		private readonly ProgressBar _bar;
		private readonly VisualElement _target;
		private readonly Label _targetName;
		private readonly VisualElement _empty;
		private readonly Row[] _rows = new Row[TradeCatalog.Goods.Count];
		private readonly VisualElement _stats;
		private readonly Label _income;
		private readonly Label _cost;
		private readonly Label _profit;
		private readonly Label _arrival;
		private readonly Label _selling;
		private readonly Label _staying;
		private readonly VisualElement _note;
		private readonly Label _noteText;
		private readonly Button _send;
		private readonly Label _sendText;
		private int _truck = -1;
		private int _town = -1;
		private int _destination = 1;

		internal DispatchTradePanel(DispatchSession session, Action changed, DispatchToasts toasts)
		{
			_session = session;
			_changed = changed;
			_toasts = toasts;

			VisualElement head = Ui.Div(this, "page-head");
			_title = Ui.Text(head, "", "page-title");
			_place = Ui.Text(head, "", "page-sub");
			VisualElement slots = Ui.Div(this, "stock-head");
			_slots = Ui.Text(slots, "", "stock-name load-slots");
			_free = Ui.Text(slots, "", "stock-value load-free");
			_bar = new ProgressBar("load-bar");
			Add(_bar);

			_target = Ui.Div(this, "stepper load-target");
			StepButton(_target, "chevron-left", "Previous town", () => StepTown(-1));
			VisualElement box = Ui.Div(_target, "stepper-value");
			box.pickingMode = PickingMode.Ignore;
			Ui.Text(box, "SELL IN", "stepper-label");
			_targetName = Ui.Text(box, "", "stepper-text");
			StepButton(_target, "chevron-right", "Next town", () => StepTown(1));

			ScrollView list = new() { horizontalScrollerVisibility = ScrollerVisibility.Hidden };
			list.AddToClassList("board");
			Add(list);
			_empty = Ui.Div(list, "empty");
			Ui.Icon(_empty, "truck", "empty-icon");
			Ui.Text(_empty, "Nothing on board for sale.", "empty-text");
			foreach (Good good in TradeCatalog.Goods)
				_rows[good.Id] = new Row(list, good, Change, Fill);

			VisualElement details = Ui.Div(this, "details card");
			_stats = Ui.Div(details, "stats");
			_income = Stat("Income");
			_cost = Stat("Trip cost");
			_profit = Stat("Profit");
			_arrival = Stat("ETA");
			_selling = Stat("To sell");
			_staying = Stat("Stays on board");
			_note = Ui.Div(details, "note tone-bad");
			Ui.Icon(_note, "warning", "note-icon");
			_noteText = Ui.Text(_note, "", "note-text");
			_send = Ui.Btn(details, "btn-primary load-send", Send);
			Ui.Icon(_send, "truck", "btn-icon");
			_sendText = Ui.Text(_send, "", "btn-text");
		}

		/// <summary>Chooses where to sell. The vehicle's own town is ignored.</summary>
		internal void SetDestination(int town)
		{
			if (town != _town)
				_destination = town;
		}

		/// <summary>Refreshes the page and returns the trip that the map should preview.</summary>
		internal DispatchQuote Refresh(int truck)
		{
			TruckSnapshot vehicle = _session.Truck(truck);
			if (truck != _truck || vehicle.town != _town)
			{
				_load.Clear();
				if (_destination == vehicle.town)
					_destination = _town >= 0 && _town != vehicle.town && truck == _truck ? _town : NextTown(vehicle.town, 1);

				_truck = truck;
				_town = vehicle.town;
			}

			ClampLoad(vehicle);
			int capacity = UpgradeRules.TruckCapacity(vehicle);
			int aboard = _session.PalletsAboard(truck);
			_title.text = Region.TruckTypes[vehicle.type].Name;
			_place.text = vehicle.Driving ? $"To {Region.Towns[vehicle.stop].Name}" : $"In {Region.Towns[vehicle.town].Name}";
			_targetName.text = Region.Towns[_destination].Name;
			Ui.Show(_target, !vehicle.Driving);
			Ui.Show(_send, !vehicle.Driving);

			TradePlan plan = _session.PlanTrade(truck, _destination, _load);
			int loading = vehicle.Driving ? 0 : plan.Loading;
			int free = capacity - aboard - loading;
			_slots.text = $"On board {aboard + loading} of {capacity}";
			_free.text = $"Free {free}";
			_bar.Set(aboard / (float)capacity, (aboard + loading) / (float)capacity);

			bool any = false;
			bool refrigerated = Region.TruckTypes[vehicle.type].Refrigerated;
			for (int good = 0; good < _rows.Length; good++)
			{
				int carried = Carried(vehicle, good);
				bool local = !vehicle.Driving && _session.Makes(vehicle.town, good);
				bool visible = local || carried > 0;
				Ui.Show(_rows[good].Root, visible);
				any |= visible;
				if (!visible)
					continue;

				int left = _session.StockLeft(vehicle.town, good);
				bool allowed = plan.Quote != null && (refrigerated || TradeCatalog.Goods[good].CargoClass == CargoClass.Dry);
				_rows[good].Bind(local, left, Chosen(good), carried, free, allowed,
					TradeCatalog.FindDemand(vehicle.Driving ? vehicle.stop : _destination, good));
			}

			Ui.Show(_empty, !any);
			ShowResult(vehicle, plan);
			return vehicle.Driving ? _session.ActiveTrip(vehicle) : plan.Quote;
		}

		private void ShowResult(TruckSnapshot vehicle, TradePlan plan)
		{
			DispatchQuote quote = vehicle.Driving ? _session.ActiveTrip(vehicle) : plan.Quote;
			string block = vehicle.Driving ? null : plan.Block;
			Ui.Show(_stats, quote != null);
			Ui.Show(_note, block != null);
			_noteText.text = block ?? "";
			_send.SetEnabled(block == null);
			_sendText.text = plan.Loading + plan.Selling + plan.Staying == 0
				? $"Drive empty to {Region.Towns[_destination].Name}"
				: $"Send to {Region.Towns[_destination].Name}";
			if (quote == null)
				return;

			int income = vehicle.Driving ? _session.ExpectedSale(_truck) : quote.Payout;
			int selling = plan.Selling;
			int staying = plan.Staying;
			if (vehicle.Driving)
			{
				selling = 0;
				foreach (CargoSnapshot lot in vehicle.cargo)
				{
					if (lot.stop == vehicle.stop && TradeCatalog.FindDemand(vehicle.stop, lot.good) != null)
						selling += lot.pallets;
				}

				staying = UpgradeRules.TradedPallets(vehicle) - selling;
			}

			int profit = income - quote.Cost;
			_income.text = $"${income}";
			_cost.text = $"${quote.Cost}";
			_profit.text = profit < 0 ? $"-${-profit}" : $"${profit}";
			Ui.Tone(_profit, profit < 0 ? "bad" : "good");
			_arrival.text = DispatchScreen.TimeText(quote.Arrival);
			_selling.text = selling.ToString();
			_staying.text = staying.ToString();
			Ui.Tone(_staying, staying > 0 ? "warn" : "");
		}

		private void ClampLoad(TruckSnapshot vehicle)
		{
			int free = UpgradeRules.TruckCapacity(vehicle) - _session.PalletsAboard(_truck);
			foreach (Good good in TradeCatalog.Goods)
			{
				int amount = Math.Min(Chosen(good.Id), Math.Min(_session.StockLeft(vehicle.town, good.Id), free));
				_load[good.Id] = amount;
				free -= amount;
			}
		}

		private void Change(int good, int step)
		{
			_load[good] = Math.Max(0, Chosen(good) + step);
			_changed();
		}

		private void Fill(int good)
		{
			_load[good] = int.MaxValue;
			TruckSnapshot vehicle = _session.Truck(_truck);
			int others = _session.PalletsAboard(_truck);
			foreach (KeyValuePair<int, int> chosen in _load)
				others += chosen.Key == good ? 0 : chosen.Value;

			_load[good] = Math.Min(_session.StockLeft(vehicle.town, good), UpgradeRules.TruckCapacity(vehicle) - others);
			_changed();
		}

		private void StepTown(int step)
		{
			_destination = NextTown(_destination, step);
			if (_destination == _town)
				_destination = NextTown(_destination, step);

			_changed();
		}

		private void Send()
		{
			int cash = _session.Cash;
			if (_session.SendTrade(_truck, _destination, _load))
			{
				_load.Clear();
				_toasts.Show("truck", $"On the road to {Region.Towns[_destination].Name} (-${cash - _session.Cash})", "info");
			}

			_changed();
		}

		private int Chosen(int good) => _load.TryGetValue(good, out int amount) ? amount : 0;

		private Label Stat(string name)
		{
			VisualElement cell = Ui.Div(_stats, "stat");
			Ui.Text(cell, name, "stat-key");
			return Ui.Text(cell, "", "stat-value");
		}

		private static int Carried(TruckSnapshot vehicle, int good)
		{
			int pallets = 0;
			foreach (CargoSnapshot lot in vehicle.cargo)
				pallets += lot.good == good ? lot.pallets : 0;

			return pallets;
		}

		private static int NextTown(int town, int step) => (town + step + Region.Towns.Count) % Region.Towns.Count;

		private static Button StepButton(VisualElement parent, string icon, string tooltip, Action action)
		{
			Button button = Ui.Btn(parent, "btn-icon-only load-step", action);
			button.tooltip = tooltip;
			Ui.Icon(button, icon);
			return button;
		}

		private sealed class Row
		{
			internal readonly VisualElement Root;
			private readonly Label _stock;
			private readonly Label _price;
			private readonly VisualElement _controls;
			private readonly Label _amount;
			private readonly Button _less;
			private readonly Button _more;
			private readonly Button _fill;

			internal Row(VisualElement parent, Good good, Action<int, int> change, Action<int> fill)
			{
				Root = Ui.Div(parent, "card load-row");
				Root.name = "load-" + good.Key;
				VisualElement top = Ui.Div(Root, "load-top");
				Ui.Div(top, good.CargoClass == CargoClass.Chilled ? "cargo-badge load-cold" : "cargo-badge").Add(DispatchArt.TradeGood(good.Id));
				VisualElement text = Ui.Div(top, "contract-main");
				VisualElement title = Ui.Div(text, "contract-top");
				Ui.Text(title, good.Name, "contract-name");
				if (good.CargoClass == CargoClass.Chilled)
					Ui.Icon(title, "snowflake", "contract-cold");

				_stock = Ui.Text(text, "", "contract-route");
				_price = Ui.Text(text, "", "contract-due");

				_controls = Ui.Div(Root, "load-controls");
				_less = StepButton(_controls, "chevron-left", "One less", () => change(good.Id, -1));
				_amount = Ui.Text(_controls, "", "stepper-text load-amount");
				_more = StepButton(_controls, "chevron-right", "One more", () => change(good.Id, 1));
				_fill = Ui.Btn(_controls, "btn-secondary load-fill", () => fill(good.Id));
				Ui.Text(_fill, "Fill", "btn-text");
			}

			internal void Bind(bool local, int left, int chosen, int carried, int free, bool allowed, Demand demand)
			{
				string aboard = carried > 0 ? $"On board {carried}" : "";
				_stock.text = !local ? aboard : carried > 0 ? $"Left in town {left - chosen} · {aboard}" : $"Left in town {left - chosen}";
				_price.text = demand == null ? "Not bought there, stays on board" : $"Up to ${demand.Price} each";
				Ui.Show(_controls, local);
				_amount.text = chosen.ToString();
				_less.SetEnabled(allowed && chosen > 0);
				_more.SetEnabled(allowed && chosen < left && free > 0);
				_fill.SetEnabled(allowed && chosen < left && free > 0);
			}
		}
	}
}
