using System;
using RDTransport.Application;
using RDTransport.Core;
using UnityEngine.UIElements;

namespace RDTransport.UI
{
	/// <summary>The truck shop: every model side by side with its picture, role, and figures.</summary>
	internal sealed class TruckShop : VisualElement
	{
		private static readonly string[] Roles =
		{
			"Small and cheap to run. Good for short, light loads.",
			"The first bulk truck. Slower, but takes a big dry load.",
			"Keeps seafood, dairy, and produce cold.",
			"Costs half as much on the road. Pays off on busy lines.",
			"The largest dry load. Fill it, because empty runs are expensive.",
			"The fastest one. Saves tight deadlines with a few pallets.",
			"Heavy dry loads for less money, at a slow pace.",
			"The largest chilled load for long routes."
		};

		private readonly DispatchSession _session;
		private readonly Label _cash;
		private readonly Label _fleet;
		private readonly Card[] _cards = new Card[Region.TruckTypes.Count];

		internal TruckShop(DispatchSession session, Action<int> buy)
		{
			_session = session;
			AddToClassList("shop");
			Ui.Show(this, false);

			VisualElement panel = Ui.Div(this, "shop-panel");
			VisualElement head = Ui.Div(panel, "shop-head");
			Ui.Text(head, "Truck shop", "page-title");
			Ui.Div(head, "grow");
			_fleet = Ui.Text(head, "", "shop-fleet");
			_cash = Ui.Text(head, "", "shop-cash");
			Button close = Ui.Btn(head, "btn-icon-only shop-close", Close);
			close.tooltip = "Close";
			Ui.Icon(close, "x");

			ScrollView list = new() { horizontalScrollerVisibility = ScrollerVisibility.Hidden };
			list.AddToClassList("shop-list");
			panel.Add(list);
			VisualElement grid = Ui.Div(list, "shop-grid");

			int capacity = 1;
			int speed = 1;
			int cost = 1;
			foreach (TruckType type in Region.TruckTypes)
			{
				capacity = Math.Max(capacity, type.Capacity);
				speed = Math.Max(speed, type.Speed);
				cost = Math.Max(cost, type.RoadCost);
			}

			for (int type = 0; type < _cards.Length; type++)
				_cards[type] = new Card(grid, type, buy, capacity, speed, cost);
		}

		internal void Open()
		{
			Refresh();
			Ui.Show(this, true);
		}

		internal void Close() => Ui.Show(this, false);

		internal void Refresh()
		{
			_cash.text = $"${_session.Cash:N0}";
			_fleet.text = $"Fleet {_session.TruckCount} / {DispatchSession.MaxFleet}";
			foreach (Card card in _cards)
				card.Refresh(_session);
		}

		private sealed class Card
		{
			private readonly int _type;
			private readonly Label _owned;
			private readonly Button _buy;
			private readonly Label _price;

			internal Card(VisualElement parent, int type, Action<int> buy, int maxCapacity, int maxSpeed, int maxCost)
			{
				_type = type;
				TruckType model = Region.TruckTypes[type];
				VisualElement card = Ui.Div(Ui.Div(parent, "shop-cell"), "shop-card");
				Ui.Div(card, "truck-stage").Add(DispatchArt.Portrait(type));

				VisualElement title = Ui.Div(card, "shop-title");
				Ui.Text(title, model.Name, "shop-name");
				if (model.Refrigerated)
					Ui.Icon(title, "snowflake", "shop-cold");

				_owned = Ui.Text(title, "", "pill tone-good");
				Ui.Text(card, Roles[type], "shop-role");
				Stat(card, "Pallets", model.Capacity.ToString(), model.Capacity / (float)maxCapacity);
				Stat(card, "Speed", $"{model.Speed}%", model.Speed / (float)maxSpeed);
				Stat(card, "Road cost", $"{model.RoadCost}%", model.RoadCost / (float)maxCost);

				_buy = Ui.Btn(card, "btn-primary", () => buy(type));
				_price = Ui.Text(_buy, "", "btn-text");
			}

			internal void Refresh(DispatchSession session)
			{
				int owned = session.CountTrucks(_type);
				Ui.Show(_owned, owned > 0);
				_owned.text = $"Owned: {owned}";

				int price = Region.TruckTypes[_type].Price;
				int missing = price - session.Cash;
				_price.text = _type == 0 ? "Starter vehicle"
					: session.TruckCount >= DispatchSession.MaxFleet ? "Fleet is full"
					: missing > 0 ? $"${price:N0} · {missing:N0} short"
					: $"Buy for ${price:N0}";
				_buy.SetEnabled(session.CanBuyTruck(_type));
			}

			private static void Stat(VisualElement parent, string name, string value, float fill)
			{
				VisualElement row = Ui.Div(parent, "shop-stat");
				Ui.Text(row, name, "shop-stat-name");
				ProgressBar bar = new();
				bar.Set(fill);
				row.Add(bar);
				Ui.Text(row, value, "shop-stat-value");
			}
		}
	}
}
