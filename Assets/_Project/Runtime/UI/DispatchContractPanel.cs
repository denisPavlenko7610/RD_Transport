using System;
using System.Collections.Generic;
using RDTransport.Application;
using RDTransport.Core;
using UnityEngine.UIElements;

namespace RDTransport.UI
{
	/// <summary>The outbound contract board for the selected town and the dispatch card for the selected contract.</summary>
	internal sealed class DispatchContractPanel : VisualElement
	{
		private const int StatCount = 6;
		private const int NoteCount = 3;

		private readonly DispatchSession _session;
		private readonly Action<int> _select;
		private readonly Action _changed;
		private readonly DispatchToasts _toasts;
		private readonly Label _title = new();
		private readonly Label _subtitle = new();
		private readonly ScrollView _board;
		private readonly VisualElement _empty;
		private readonly List<Card> _cards = new();
		private readonly Label _detailTitle;
		private readonly Label _detailPill;
		private readonly Label _from;
		private readonly Label _to;
		private readonly Label _via;
		private readonly VisualElement _legRow;
		private readonly Label[] _statKey = new Label[StatCount];
		private readonly Label[] _statValue = new Label[StatCount];
		private readonly VisualElement[] _statCell = new VisualElement[StatCount];
		private readonly VisualElement[] _note = new VisualElement[NoteCount];
		private readonly Label[] _noteText = new Label[NoteCount];
		private readonly VisualElement[] _noteIcon = new VisualElement[NoteCount];
		private readonly VisualElement _placeholder;
		private readonly VisualElement _content;
		private readonly Button _itinerary;
		private readonly Label _itineraryText;
		private readonly Button _action;
		private readonly Label _actionText;
		private readonly VisualElement _actionIcon;
		private int _order = -1;
		private int _truck;

		internal DispatchContractPanel(DispatchSession session, Action<int> select, Action changed, DispatchToasts toasts)
		{
			_session = session;
			_select = select;
			_changed = changed;
			_toasts = toasts;
			AddToClassList("contracts");

			VisualElement head = Ui.Div(this, "page-head");
			_title.AddToClassList("lbl");
			_subtitle.AddToClassList("lbl");
			_title.AddToClassList("page-title");
			head.Add(_title);
			_subtitle.AddToClassList("page-sub");
			head.Add(_subtitle);

			_board = new ScrollView { horizontalScrollerVisibility = ScrollerVisibility.Hidden };
			_board.AddToClassList("board");
			Add(_board);

			_empty = Ui.Div(_board, "empty");
			Ui.Icon(_empty, "package-open", "empty-icon");
			Ui.Text(_empty, "No outbound contracts in this town.", "empty-text");

			VisualElement details = Ui.Div(this, "details card");
			VisualElement header = Ui.Div(details, "details-head");
			_detailTitle = Ui.Text(header, "", "details-title");
			_detailPill = Ui.Text(header, "", "pill");

			_placeholder = Ui.Div(details, "placeholder");
			Ui.Icon(_placeholder, "map-pin", "placeholder-icon");
			Ui.Text(_placeholder, "Select a contract to preview its dispatch.", "placeholder-text");

			_content = Ui.Div(details, "details-content");
			_legRow = Ui.Div(_content, "leg");
			Ui.Icon(_legRow, "map-pin", "leg-icon leg-from");
			_from = Ui.Text(_legRow, "", "leg-name");
			Ui.Icon(_legRow, "arrow-right", "leg-arrow");
			Ui.Icon(_legRow, "flag", "leg-icon leg-to");
			_to = Ui.Text(_legRow, "", "leg-name");
			_via = Ui.Text(_legRow, "", "leg-via");

			VisualElement stats = Ui.Div(_content, "stats");
			for (int index = 0; index < StatCount; index++)
			{
				VisualElement cell = Ui.Div(stats, "stat");
				_statKey[index] = Ui.Text(cell, "", "stat-key");
				_statValue[index] = Ui.Text(cell, "", "stat-value");
				_statCell[index] = cell;
			}

			VisualElement notes = Ui.Div(_content, "notes");
			for (int index = 0; index < NoteCount; index++)
			{
				VisualElement note = Ui.Div(notes, "note");
				_noteIcon[index] = Ui.Icon(note, "info", "note-icon");
				_noteText[index] = Ui.Text(note, "", "note-text");
				_note[index] = note;
			}

			_itinerary = Ui.Btn(details, "btn-secondary", CycleItinerary);
			Ui.Icon(_itinerary, "route", "btn-icon");
			_itineraryText = Ui.Text(_itinerary, "", "btn-text");
			_action = Ui.Btn(details, "btn-primary", Act);
			_actionIcon = Ui.Icon(_action, "truck", "btn-icon");
			_actionText = Ui.Text(_action, "", "btn-text");
		}

		/// <summary>Refreshes the board and the dispatch card, and returns the quote the map should preview.</summary>
		internal DispatchQuote Refresh(int town, int order, int truck)
		{
			bool moved = order != _order;
			_order = order;
			_truck = truck;
			_title.text = Region.Towns[town].Name;
			int rows = 0;

			while (_cards.Count < _session.Contracts.Count)
			{
				int id = _cards.Count;
				_cards.Add(new Card(_board, _session.Contracts[id], _session.RenewableGood(id), _select));
			}

			foreach (Contract contract in _session.Contracts)
			{
				Card card = _cards[contract.Id];
				bool visible = _session.BoardTown(contract.Id) == town;
				Ui.Show(card.Button, visible);
				if (!visible)
					continue;

				rows++;
				card.Bind(_session, contract, order == contract.Id);
			}

			if (moved && order >= 0 && _cards[order].Button.resolvedStyle.display == DisplayStyle.Flex)
				_board.schedule.Execute(() => _board.ScrollTo(_cards[order].Button)).StartingIn(1);

			_subtitle.text = rows == 0 ? "Nothing waiting" : rows == 1 ? "1 contract" : $"{rows} contracts";
			Ui.Show(_empty, rows == 0);
			return RefreshDetails();
		}

		private DispatchQuote RefreshDetails()
		{
			Ui.Show(_action, false);
			Ui.Show(_itinerary, false);
			Ui.Show(_placeholder, _order < 0);
			Ui.Show(_content, _order >= 0);
			Ui.Show(_detailPill, _order >= 0);
			SetNotes();

			if (_order < 0)
			{
				_detailTitle.text = "Dispatch";
				return null;
			}

			Contract contract = _session.Contracts[_order];
			OrderStatus status = _session.Status(_order);
			DispatchQuote quote = null;
			_detailTitle.text = contract.Cargo;
			SetPill(_detailPill, _order);
			_from.text = Region.Towns[contract.Origin].Name;
			_to.text = Region.Towns[contract.Destination].Name;
			int via = _session.Via(_order);
			Ui.Show(_via, via >= 0);
			_via.text = via >= 0 ? $"via {Region.Towns[via].Name}" : "";
			long deadline = _session.Deadline(_order);
			string due = DispatchScreen.TimeText(deadline);
			string freight = contract.CargoClass == CargoClass.Chilled ? "Chilled" : "Dry";

			switch (status)
			{
				case OrderStatus.Offered:
					SetStats(
						("Payout", $"${contract.Payout}", "good"),
						("Deadline", due, ""),
						("Volume", $"{contract.Volume} pallets", ""),
						("Freight", freight, contract.CargoClass == CargoClass.Chilled ? "cold" : ""));
					if (contract.CargoClass == CargoClass.Chilled)
						SetNote(0, "snowflake", "Chilled cargo. A reefer is required.", "cold");

					if (_session.Expired(_order))
						SetNote(1, "warning", "This offer has expired.", "bad");
					else
						ShowAction("Accept contract", "circle-check", true);

					break;

				case OrderStatus.Accepted:
				case OrderStatus.AtDepot:
					if (status == OrderStatus.Accepted)
						ShowItinerary();

					quote = _session.Quote(_order, _truck);
					string block = _session.DispatchBlock(_order, _truck, quote);
					bool transfer = quote.Stop != contract.Destination;
					int margin = quote.Payout - quote.Cost;
					SetStats(
						("ETA", DispatchScreen.TimeText(quote.Arrival), quote.Arrival > deadline ? "warn" : ""),
						("Deadline", due, ""),
						("Leg cost", $"${quote.Cost}", ""),
						transfer ? ("Handling", $"${quote.Handling}", "") : ("Payout", $"${quote.Payout}", "good"),
						transfer ? ("At transfer", "No payout", "") : ("Margin", $"{(margin < 0 ? "-" : "")}${Math.Abs(margin)}", margin < 0 ? "bad" : "good"),
						("Empty run", quote.Pickup.Ticks > 0 ? $"{quote.Pickup.Ticks} min" : "None", quote.Pickup.Ticks > 0 ? "warn" : ""));

					int note = 0;
					if (quote.VehiclePremium > 0)
						SetNote(note++, "snowflake", $"Includes a ${quote.VehiclePremium} reefer operating charge.", "cold");

					if (status == OrderStatus.AtDepot && _session.ReadyAt(_order) > _session.Tick)
						SetNote(note, "timer", $"Ready {DispatchScreen.TimeText(_session.ReadyAt(_order))}.", "warn");
					else if (block != null)
						SetNote(note, "warning", block, "bad");

					ShowAction(transfer ? "Dispatch to transfer depot" : "Dispatch selected vehicle", "truck", block == null);
					break;

				case OrderStatus.InTransit:
					for (int index = 0; index < _session.TruckCount; index++)
					{
						TruckSnapshot truck = _session.Truck(index);
						if (truck.Carries(_order))
						{
							quote = _session.ActiveTrip(truck);
							break;
						}
					}

					bool unloading = quote.Stop != contract.Destination;
					SetStats(
						("Heading to", Region.Towns[quote.Stop].Name, ""),
						("ETA", DispatchScreen.TimeText(quote.Arrival), quote.Arrival > deadline ? "warn" : ""),
						("Deadline", due, ""),
						unloading ? ("At transfer", "No payout", "") : ("Expected", $"${_session.DeliveryPayout(_order, quote.Arrival)}", "good"));
					if (unloading)
						SetNote(0, "warehouse", "Payment arrives at the final destination.", "info");

					break;

				case OrderStatus.Delivered:
					SetStats(
						("Payout", $"${_session.Payout(_order)}", "good"),
						("Delivered to", Region.Towns[contract.Destination].Name, ""),
						("Volume", $"{contract.Volume} pallets", ""));
					SetNote(0, "circle-check", "Payout received.", "good");
					break;
			}

			return quote;
		}

		private void ShowItinerary()
		{
			if (!_session.CanTransferVia(_order, Region.Home) && !_session.CanTransferVia(_order, DispatchSession.Ridge))
				return;

			int via = _session.Via(_order);
			_itineraryText.text = via < 0 ? "Routing: direct" : $"Routing: via {Region.Towns[via].Name}";
			Ui.Show(_itinerary, true);
		}

		private void CycleItinerary()
		{
			int via = _session.Via(_order);
			int next = -1;
			if (via < Region.Home && _session.CanTransferVia(_order, Region.Home))
				next = Region.Home;
			else if (via < DispatchSession.Ridge && _session.CanTransferVia(_order, DispatchSession.Ridge))
				next = DispatchSession.Ridge;

			if (_session.SetTransfer(_order, next))
				_changed();
		}

		private void Act()
		{
			Contract contract = _session.Contracts[_order];
			bool accepting = _session.Status(_order) == OrderStatus.Offered;
			int cash = _session.Cash;
			bool success = accepting ? _session.Accept(_order) : _session.Dispatch(_order, _truck);
			if (success)
			{
				if (accepting)
					_toasts.Show("circle-check", $"Accepted: {contract.Cargo}", "good");
				else
					_toasts.Show("truck", $"Dispatched: {contract.Cargo} (-${cash - _session.Cash})", "info");
			}

			_changed();
		}

		private void ShowAction(string title, string icon, bool enabled)
		{
			_actionText.text = title;
			Ui.SetIcon(_actionIcon, icon);
			Ui.Show(_action, true);
			_action.SetEnabled(enabled);
		}

		private void SetStats(params (string Key, string Value, string Tone)[] stats)
		{
			for (int index = 0; index < StatCount; index++)
			{
				bool used = index < stats.Length;
				Ui.Show(_statCell[index], used);
				if (!used)
					continue;

				_statKey[index].text = stats[index].Key;
				_statValue[index].text = stats[index].Value;
				Ui.Tone(_statValue[index], stats[index].Tone);
			}
		}

		private void SetNotes()
		{
			foreach (VisualElement note in _note)
				Ui.Show(note, false);
		}

		private void SetNote(int index, string icon, string text, string tone)
		{
			if (index >= NoteCount)
				return;

			Ui.Show(_note[index], true);
			Ui.SetIcon(_noteIcon[index], icon);
			_noteText[index].text = text;
			Ui.Tone(_note[index], tone);
		}

		private void SetPill(Label pill, int order)
		{
			(string text, string tone) = StatusOf(_session, order);
			pill.text = text;
			Ui.Tone(pill, tone);
		}

		internal static (string Text, string Tone) StatusOf(DispatchSession session, int order)
		{
			if (session.Expired(order))
				return ("Expired", "bad");

			return session.Status(order) switch
			{
				OrderStatus.Offered => ("Available", "info"),
				OrderStatus.Accepted => ("Accepted", "accent"),
				OrderStatus.InTransit => ("En route", "warn"),
				OrderStatus.AtDepot => session.ReadyAt(order) > session.Tick ? ("Handling", "warn") : ("Ready at depot", "good"),
				_ => ("Delivered", "good")
			};
		}

		private sealed class Card
		{
			internal readonly Button Button;
			private readonly Label _name;
			private readonly Label _route;
			private readonly Label _due;
			private readonly Label _pay;
			private readonly Label _pill;
			private readonly VisualElement _cold;
			private readonly SpriteCell _art;

			internal Card(VisualElement parent, Contract contract, int good, Action<int> select)
			{
				int id = contract.Id;
				Button = Ui.Btn(parent, "contract", () => select(id));
				Button.EnableInClassList("cold-contract", contract.CargoClass == CargoClass.Chilled);

				VisualElement badge = Ui.Div(Button, "cargo-badge");
				badge.pickingMode = PickingMode.Ignore;
				_art = good < 0 ? DispatchArt.Good(id) : DispatchArt.TradeGood(good);
				badge.Add(_art);

				VisualElement main = Ui.Div(Button, "contract-main");
				main.pickingMode = PickingMode.Ignore;
				VisualElement top = Ui.Div(main, "contract-top");
				top.pickingMode = PickingMode.Ignore;
				_name = Ui.Text(top, contract.Cargo, "contract-name");
				_cold = Ui.Icon(top, "snowflake", "contract-cold");
				_route = Ui.Text(main, "", "contract-route");
				_due = Ui.Text(main, "", "contract-due");

				VisualElement side = Ui.Div(Button, "contract-side");
				side.pickingMode = PickingMode.Ignore;
				_pay = Ui.Text(side, $"${contract.Payout}", "contract-pay");
				_pill = Ui.Text(side, "", "pill");
				Ui.Show(_cold, contract.CargoClass == CargoClass.Chilled);
			}

			internal void Bind(DispatchSession session, Contract contract, bool selected)
			{
				Button.EnableInClassList("selected", selected);
				_name.text = contract.Cargo;
				_pay.text = $"${contract.Payout}";
				int good = session.RenewableGood(contract.Id);
				if (good >= 0)
					_art.SetCell(good);
				_route.text = $"To {Region.Towns[contract.Destination].Name} · {contract.Volume} pallets";
				_due.text = $"Due {DispatchScreen.TimeText(session.Deadline(contract.Id))}";
				(string text, string tone) = StatusOf(session, contract.Id);
				_pill.text = text;
				Ui.Tone(_pill, tone);
				Button.EnableInClassList("done", session.Status(contract.Id) == OrderStatus.Delivered);
			}
		}
	}
}
