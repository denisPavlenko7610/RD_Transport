using System;
using System.Collections.Generic;
using RDTransport.Application;
using RDTransport.Core;
using UnityEngine.UIElements;

namespace RDTransport.UI
{
	/// <summary>The loading page: goods of the vehicle's town, its free slots, the stops, and the trip result.</summary>
	internal sealed class DispatchTradePanel : VisualElement
	{
		private readonly DispatchSession _session;
		private readonly Action _changed;
		private readonly DispatchToasts _toasts;
		private readonly List<Draft> _stops = new() { new Draft(1) };
		private readonly Label _title;
		private readonly Label _place;
		private readonly Label _slots;
		private readonly Label _free;
		private readonly ProgressBar _bar;
		private readonly VisualElement _route;
		private readonly Chip[] _chips = new Chip[Region.Towns.Count - 1];
		private readonly Button _add;
		private readonly VisualElement _edit;
		private readonly Button _earlier;
		private readonly Button _later;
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
		private int _selected;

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

			_route = Ui.Div(this, "load-route");
			ScrollView chips = new(ScrollViewMode.Horizontal)
			{
				horizontalScrollerVisibility = ScrollerVisibility.Hidden,
				verticalScrollerVisibility = ScrollerVisibility.Hidden
			};
			chips.AddToClassList("load-chips");
			_route.Add(chips);
			for (int index = 0; index < _chips.Length; index++)
				_chips[index] = new Chip(chips, index, Select);

			_add = StepButton(_route, "plus", "Add a stop", AddStop);
			_add.AddToClassList("load-add");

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
			_edit = Ui.Div(list, "load-edit");
			_earlier = EditButton("Earlier", () => MoveStop(-1));
			_later = EditButton("Later", () => MoveStop(1));
			EditButton("Remove", RemoveStop);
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

		/// <summary>
		/// Chooses where the selected stop sells. A town that already is a stop gets selected instead. The vehicle's own town
		/// is ignored.
		/// </summary>
		internal void SetDestination(int town)
		{
			int existing = _stops.FindIndex(stop => stop.Town == town);
			if (existing >= 0)
				_selected = existing;
			else if (town != _town)
				_stops[_selected].Town = town;
		}

		/// <summary>Refreshes the page and returns the trip that the map should preview.</summary>
		internal DispatchQuote Refresh(int truck)
		{
			TruckSnapshot vehicle = _session.Truck(truck);
			if (truck != _truck || vehicle.town != _town)
			{
				int destination = _stops[0].Town;
				if (destination == vehicle.town)
					destination = _town >= 0 && _town != vehicle.town && truck == _truck ? _town : NextTown(vehicle.town, 1);

				ClearStops(destination);
				_truck = truck;
				_town = vehicle.town;
			}

			ClampLoad(vehicle);
			bool driving = vehicle.Driving;
			int capacity = UpgradeRules.TruckCapacity(vehicle);
			int aboard = _session.PalletsAboard(truck);
			_title.text = Region.TruckTypes[vehicle.type].Name;
			_place.text = driving ? $"To {Region.Towns[vehicle.stop].Name}" : $"In {Region.Towns[vehicle.town].Name}";
			_targetName.text = Region.Towns[_stops[_selected].Town].Name;
			Ui.Show(_target, !driving);
			Ui.Show(_send, !driving);
			Ui.Show(_add, !driving);
			Ui.Show(_edit, !driving && _stops.Count > 1);
			_target.SetEnabled(_stops.Count < _chips.Length);
			_add.SetEnabled(_stops.Count < _chips.Length);
			_earlier.SetEnabled(_selected > 0);
			_later.SetEnabled(_selected < _stops.Count - 1);

			TradePlan plan = driving ? _session.ActivePlan(truck) : _session.PlanTrip(truck, Trip());
			int free = capacity - aboard - plan.Loading;
			_slots.text = $"On board {aboard + plan.Loading} of {capacity}";
			_free.text = $"Free {free}";
			_bar.Set(aboard / (float)capacity, (aboard + plan.Loading) / (float)capacity);
			Ui.Show(_route, !driving || plan.Stops.Count > 0);
			for (int index = 0; index < _chips.Length; index++)
			{
				bool used = index < (driving ? plan.Stops.Count : _stops.Count);
				Ui.Show(_chips[index].Button, used);
				if (used)
					_chips[index].Bind(index, driving ? plan.Stops[index].Town : _stops[index].Town,
						index < plan.Stops.Count ? plan.Stops[index].Free : free, !driving && index == _selected);
			}

			List<int> route = new();
			for (int index = 0; index <= _selected; index++)
				route.Add(_stops[index].Town);

			bool any = false;
			bool refrigerated = Region.TruckTypes[vehicle.type].Refrigerated;
			for (int good = 0; good < _rows.Length; good++)
			{
				int carried = Carried(vehicle, good);
				bool local = !driving && _session.Makes(vehicle.town, good);
				bool visible = local || carried > 0;
				Ui.Show(_rows[good].Root, visible);
				any |= visible;
				if (!visible)
					continue;

				int chosen = Chosen(_selected, good);
				int left = _session.StockLeft(vehicle.town, good) - (Planned(good) - chosen);
				bool allowed = plan.Quote != null && (refrigerated || TradeCatalog.Goods[good].CargoClass == CargoClass.Dry);
				int town = driving ? SaleTown(vehicle, good) : _stops[_selected].Town;
				_rows[good].Bind(local, left, chosen, carried, free, allowed, TradeCatalog.FindDemand(town, good),
					driving ? _session.PriceSteps(truck, town, good) : _session.PriceSteps(truck, route, good));
			}

			Ui.Show(_empty, !any);
			ShowResult(vehicle, plan);
			return driving ? _session.ActiveTrip(vehicle) : plan.Quote;
		}

		private void ShowResult(TruckSnapshot vehicle, TradePlan plan)
		{
			DispatchQuote quote = plan.Quote;
			Ui.Show(_stats, quote != null);
			Ui.Show(_note, plan.Block != null);
			_noteText.text = plan.Block ?? "";
			_send.SetEnabled(plan.Block == null);
			string target = _stops.Count == 1 ? Region.Towns[_stops[0].Town].Name : $"{_stops.Count} stops";
			_sendText.text = plan.Loading + plan.Selling + plan.Staying == 0 ? $"Drive empty to {target}" : $"Send to {target}";
			if (quote == null)
				return;

			int profit = quote.Payout - quote.Cost;
			_income.text = $"${quote.Payout}";
			_cost.text = $"${quote.Cost}";
			_profit.text = profit < 0 ? $"-${-profit}" : $"${profit}";
			Ui.Tone(_profit, profit < 0 ? "bad" : "good");
			_arrival.text = DispatchScreen.TimeText(quote.Arrival);
			_selling.text = plan.Selling.ToString();
			_staying.text = plan.Staying.ToString();
			Ui.Tone(_staying, plan.Staying > 0 ? "warn" : "");
		}

		private void ClampLoad(TruckSnapshot vehicle)
		{
			int free = UpgradeRules.TruckCapacity(vehicle) - _session.PalletsAboard(_truck);
			foreach (Good good in TradeCatalog.Goods)
			{
				int left = _session.StockLeft(vehicle.town, good.Id);
				for (int index = 0; index < _stops.Count; index++)
				{
					int amount = Math.Min(Chosen(index, good.Id), Math.Min(left, free));
					_stops[index].Load[good.Id] = amount;
					left -= amount;
					free -= amount;
				}
			}
		}

		private void Change(int good, int step)
		{
			_stops[_selected].Load[good] = Math.Max(0, Chosen(_selected, good) + step);
			_changed();
		}

		private void Fill(int good)
		{
			TruckSnapshot vehicle = _session.Truck(_truck);
			int own = Chosen(_selected, good);
			int others = _session.PalletsAboard(_truck) - own;
			foreach (Good item in TradeCatalog.Goods)
				others += Planned(item.Id);

			_stops[_selected].Load[good] = Math.Min(_session.StockLeft(vehicle.town, good) - (Planned(good) - own),
				UpgradeRules.TruckCapacity(vehicle) - others);
			_changed();
		}

		private void StepTown(int step)
		{
			int town = _stops[_selected].Town;
			do
				town = NextTown(town, step);
			while (IsTaken(town) && town != _stops[_selected].Town);

			_stops[_selected].Town = town;
			_changed();
		}

		private void Select(int stop)
		{
			if (stop < _stops.Count)
				_selected = stop;

			_changed();
		}

		private void AddStop()
		{
			if (_stops.Count >= _chips.Length)
				return;

			int town = _stops[^1].Town;
			while (IsTaken(town))
				town = NextTown(town, 1);

			_stops.Add(new Draft(town));
			_selected = _stops.Count - 1;
			_changed();
		}

		private void MoveStop(int step)
		{
			int other = _selected + step;
			if (other < 0 || other >= _stops.Count)
				return;

			(_stops[_selected], _stops[other]) = (_stops[other], _stops[_selected]);
			_selected = other;
			_changed();
		}

		private void RemoveStop()
		{
			if (_stops.Count == 1)
				return;

			_stops.RemoveAt(_selected);
			_selected = Math.Min(_selected, _stops.Count - 1);
			_changed();
		}

		private void ClearStops(int destination)
		{
			_stops.Clear();
			_stops.Add(new Draft(destination));
			_selected = 0;
		}

		private bool IsTaken(int town) => town == _town || _stops.Exists(stop => stop.Town == town);

		private TradeStop[] Trip() => _stops.ConvertAll(stop => new TradeStop(stop.Town, stop.Load)).ToArray();

		private void Send()
		{
			int cash = _session.Cash;
			int first = _stops[0].Town;
			if (_session.SendTrip(_truck, Trip()))
			{
				ClearStops(first);
				_toasts.Show("truck", $"On the road to {Region.Towns[first].Name} (-${cash - _session.Cash})", "info");
			}

			_changed();
		}

		private int Chosen(int stop, int good) => _stops[stop].Load.TryGetValue(good, out int amount) ? amount : 0;

		/// <summary>Pallets of a good chosen for all stops.</summary>
		private int Planned(int good)
		{
			int pallets = 0;
			for (int index = 0; index < _stops.Count; index++)
				pallets += Chosen(index, good);

			return pallets;
		}

		private Button EditButton(string text, Action action)
		{
			Button button = Ui.Btn(_edit, "btn-secondary load-edit-btn", action);
			Ui.Text(button, text, "btn-text");
			return button;
		}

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

		private static int SaleTown(TruckSnapshot vehicle, int good)
		{
			foreach (int town in vehicle.RemainingStops())
			{
				if (Array.Exists(vehicle.cargo, lot => lot.good == good && lot.stop == town))
					return town;
			}

			return vehicle.stop;
		}

		private static int NextTown(int town, int step) => (town + step + Region.Towns.Count) % Region.Towns.Count;

		private static Button StepButton(VisualElement parent, string icon, string tooltip, Action action)
		{
			Button button = Ui.Btn(parent, "btn-icon-only load-step", action);
			button.tooltip = tooltip;
			Ui.Icon(button, icon);
			return button;
		}

		/// <summary>A stop that the player is planning and the pallets by good to load for it.</summary>
		private sealed class Draft
		{
			internal readonly Dictionary<int, int> Load = new();
			internal int Town;

			internal Draft(int town) => Town = town;
		}

		private sealed class Chip
		{
			internal readonly Button Button;
			private readonly Label _name;
			private readonly Label _free;

			internal Chip(VisualElement parent, int index, Action<int> select)
			{
				Button = Ui.Btn(parent, "btn-secondary load-chip", () => select(index));
				_name = Ui.Text(Button, "", "load-chip-name");
				_free = Ui.Text(Button, "", "load-chip-free");
			}

			internal void Bind(int index, int town, int free, bool selected)
			{
				_name.text = $"{index + 1}. {Region.Towns[town].Name}";
				_free.text = $"Free after: {free}";
				Button.EnableInClassList("selected", selected);
			}
		}

		private sealed class Row
		{
			private const int ShownSteps = 2;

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

			internal void Bind(bool local, int left, int chosen, int carried, int free, bool allowed, Demand demand, IReadOnlyList<PriceStep> steps)
			{
				string aboard = carried > 0 ? $"On board {carried}" : "";
				_stock.text = !local ? aboard : carried > 0 ? $"Left in town {left - chosen} · {aboard}" : $"Left in town {left - chosen}";
				_price.text = demand == null ? "Not bought there, stays on board" : PriceText(steps, demand.Price);
				Ui.Show(_controls, local);
				_amount.text = chosen.ToString();
				_less.SetEnabled(allowed && chosen > 0);
				_more.SetEnabled(allowed && chosen < left && free > 0);
				_fill.SetEnabled(allowed && chosen < left && free > 0);
			}

			private static string PriceText(IReadOnlyList<PriceStep> steps, int fullPrice)
			{
				if (steps.Count == 0)
					return $"Full price ${fullPrice}";

				string text = steps[0].Price == fullPrice ? "" : $"Full price ${fullPrice} is used up. ";
				int shown = Math.Min(steps.Count, ShownSteps);
				for (int index = 0; index < shown; index++)
					text += $"{(index == 0 ? "" : ", then ")}{steps[index].Pallets} at ${steps[index].Price}";

				return steps.Count > shown ? $"{text}, down to ${steps[^1].Price}" : text;
			}
		}
	}
}
