using System;
using RDTransport.Application;
using RDTransport.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace RDTransport.UI
{
	internal sealed class DispatchFleetStrip : VisualElement
	{
		private readonly DispatchSession _session;
		private readonly Card[] _cards = new Card[Region.TruckTypes.Count];
		private readonly Button[] _purchases = new Button[Region.TruckTypes.Count];

		internal DispatchFleetStrip(DispatchSession session, Action<int> select, Action<int> buy)
		{
			_session = session;
			AddToClassList("fleet-strip");

			VisualElement heading = Ui.Div(this, "strip-heading");
			Ui.Icon(heading, "truck", "strip-icon");
			Ui.Text(heading, "FLEET", "strip-label");

			for (int index = 0; index < _cards.Length; index++)
				_cards[index] = new Card(this, index, select);

			for (int type = 1; type < _purchases.Length; type++)
			{
				int value = type;
				TruckType definition = Region.TruckTypes[type];
				Button button = Ui.Btn(this, "buy-card", () => buy(value));
				button.tooltip = definition.Refrigerated
					? "Refrigerated. Carries dry and chilled freight."
					: $"Carries {definition.Capacity} pallets of dry freight.";
				Ui.Icon(button, "plus", "buy-plus");
				VisualElement text = Ui.Div(button, "buy-text");
				text.pickingMode = PickingMode.Ignore;
				Ui.Text(text, $"Buy {definition.Name}", "buy-name");
				Ui.Text(text, $"${definition.Price:N0} · {definition.Capacity} pallets", "buy-meta");
				_purchases[type] = button;
			}
		}

		internal void Refresh(int selected)
		{
			for (int index = 0; index < _cards.Length; index++)
			{
				Card card = _cards[index];
				bool owned = index < _session.TruckCount;
				Ui.Show(card.Button, owned);
				if (!owned)
					continue;

				TruckSnapshot truck = _session.Truck(index);
				TruckType type = Region.TruckTypes[truck.type];
				DispatchArt.SetVehicle(card.Art, truck.type);
				card.Button.EnableInClassList("selected", selected == index);
				card.Button.EnableInClassList("cold-vehicle", type.Refrigerated);
				card.Name.text = type.Name;
				string place = truck.Driving
					? $"To {Region.Towns[truck.stop].Name}"
					: Region.Towns[truck.town].Name;
				card.Capacity.text = DispatchSession.TruckCapacity(truck).ToString();
				card.Meta.text = place;
				Ui.Show(card.Cold, type.Refrigerated);
				Ui.Show(card.Line, truck.Line != null);
				Ui.Show(card.Progress, truck.Driving);

				// The per-frame progress update reads these cached values instead of rebuilding the trip.
				card.Total = 0;
				if (truck.Driving)
				{
					DispatchQuote trip = _session.ActiveTrip(truck);
					card.Departure = truck.departure;
					card.Total = Mathf.Max(1, trip.Pickup.Ticks + trip.Delivery.Ticks);
				}
			}

			for (int type = 1; type < _purchases.Length; type++)
			{
				Button purchase = _purchases[type];
				Ui.Show(purchase, !_session.HasTruckType(type));
				purchase.SetEnabled(_session.Cash >= Region.TruckTypes[type].Price);
			}

			Draw(0);
		}

		internal void Draw(float partialTick)
		{
			foreach (Card card in _cards)
			{
				if (card.Total > 0)
					card.Progress.Set((_session.Tick - card.Departure + partialTick) / card.Total);
			}
		}

		private sealed class Card
		{
			internal readonly Button Button;
			internal readonly VisualElement Art;
			internal readonly Label Name;
			internal readonly Label Meta;
			internal readonly Label Capacity;
			internal readonly VisualElement Cold;
			internal readonly Label Line;
			internal readonly ProgressBar Progress;
			internal int Departure;
			internal int Total;

			internal Card(VisualElement parent, int index, Action<int> select)
			{
				Button = Ui.Btn(parent, "fleet-card", () => select(index));
				VisualElement stage = Ui.Div(Button, "fleet-stage");
				stage.pickingMode = PickingMode.Ignore;
				Art = DispatchArt.Vehicle(0);
				stage.Add(Art);

				VisualElement info = Ui.Div(Button, "fleet-info");
				info.pickingMode = PickingMode.Ignore;
				VisualElement title = Ui.Div(info, "fleet-title");
				title.pickingMode = PickingMode.Ignore;
				Name = Ui.Text(title, "", "fleet-name");
				Cold = Ui.Icon(title, "snowflake", "fleet-cold");
				Line = Ui.Text(title, "LINE", "pill pill-mini");
				Ui.Div(title, "grow").pickingMode = PickingMode.Ignore;
				VisualElement capacity = Ui.Div(title, "fleet-cap");
				capacity.pickingMode = PickingMode.Ignore;
				Ui.Icon(capacity, "package", "fleet-cap-icon");
				Capacity = Ui.Text(capacity, "", "fleet-cap-text");
				capacity.tooltip = "Pallet capacity";
				Meta = Ui.Text(info, "", "fleet-meta");
				Progress = new ProgressBar("fleet-progress");
				info.Add(Progress);
			}
		}
	}
}
