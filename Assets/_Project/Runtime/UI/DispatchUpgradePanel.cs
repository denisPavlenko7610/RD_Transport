using System;
using RDTransport.Application;
using RDTransport.Core;
using UnityEngine.UIElements;

namespace RDTransport.UI
{
	internal sealed class DispatchUpgradePanel : ScrollView
	{
		private static readonly string[] DepotNames = { "Dry storage", "Cold storage", "Handling" };
		private static readonly string[] DepotIcons = { "boxes", "snowflake", "timer" };
		private static readonly string[] TruckNames = { "Capacity", "Speed", "Road costs" };
		private static readonly string[] TruckIcons = { "package", "gauge", "coins" };

		private readonly DispatchSession _session;
		private readonly Action _changed;
		private readonly DispatchToasts _toasts;
		private readonly VisualElement _depot;
		private readonly Label _depotTitle;
		private readonly Label _truckTitle;
		private readonly Row[] _depotRows = new Row[DepotNames.Length];
		private readonly Row[] _truckRows = new Row[TruckNames.Length];
		private int _town;
		private int _truck;

		internal DispatchUpgradePanel(DispatchSession session, Action changed, DispatchToasts toasts)
		{
			_session = session;
			_changed = changed;
			_toasts = toasts;
			horizontalScrollerVisibility = ScrollerVisibility.Hidden;
			AddToClassList("page-scroll");

			_depot = Ui.Div(this, "card");
			VisualElement depotHead = Ui.Div(_depot, "card-head");
			Ui.Icon(depotHead, "warehouse", "card-icon");
			_depotTitle = Ui.Text(depotHead, "", "card-title");
			for (int index = 0; index < _depotRows.Length; index++)
			{
				DepotUpgrade kind = (DepotUpgrade)index;
				string name = DepotNames[index];
				_depotRows[index] = new Row(_depot, DepotIcons[index], name, () =>
				{
					if (_session.UpgradeDepot(_town, kind))
					{
						_toasts.Show("circle-check", $"Upgraded: {name}", "good");
						_changed();
					}
				});
			}

			VisualElement vehicle = Ui.Div(this, "card");
			VisualElement truckHead = Ui.Div(vehicle, "card-head");
			Ui.Icon(truckHead, "truck", "card-icon");
			_truckTitle = Ui.Text(truckHead, "", "card-title");
			for (int index = 0; index < _truckRows.Length; index++)
			{
				TruckUpgrade kind = (TruckUpgrade)index;
				string name = TruckNames[index];
				_truckRows[index] = new Row(vehicle, TruckIcons[index], name, () =>
				{
					if (_session.UpgradeTruck(_truck, kind))
					{
						_toasts.Show("circle-check", $"Upgraded: {name}", "good");
						_changed();
					}
				});
			}
		}

		internal void Refresh(int town, int truck)
		{
			_town = town;
			_truck = truck;

			bool depotOpen = _session.HasDepot(town);
			Ui.Show(_depot, depotOpen);
			if (depotOpen)
			{
				_depotTitle.text = $"Depot · {Region.Towns[town].Name}";
				for (int index = 0; index < _depotRows.Length; index++)
				{
					DepotUpgrade kind = (DepotUpgrade)index;
					if (kind == DepotUpgrade.ColdStorage && !_session.HasColdStorage(town))
					{
						_depotRows[index].Locked("Install cold storage at this depot first");
						continue;
					}

					string unit = kind == DepotUpgrade.Handling ? " min per load" : " pallets";
					_depotRows[index].Set(_session.DepotOffer(town, kind), unit);
				}
			}

			TruckSnapshot vehicle = _session.Truck(truck);
			string name = Region.TruckTypes[vehicle.type].Name;
			_truckTitle.text = vehicle.Driving ? $"{name} · upgrades after arrival" : $"Vehicle · {name}";
			for (int index = 0; index < _truckRows.Length; index++)
			{
				TruckUpgrade kind = (TruckUpgrade)index;
				string unit = kind == TruckUpgrade.Capacity ? " pallets" : "% of base";
				_truckRows[index].Set(_session.TruckOffer(truck, kind), unit);
			}
		}

		private sealed class Row
		{
			private readonly VisualElement _root;
			private readonly Label _detail;
			private readonly Label _price;
			private readonly Button _buy;
			private readonly VisualElement[] _pips = new VisualElement[DispatchSession.MaxUpgradeLevel];

			internal Row(VisualElement parent, string icon, string name, Action buy)
			{
				_root = Ui.Div(parent, "upgrade");
				VisualElement badge = Ui.Div(_root, "upgrade-badge");
				Ui.Icon(badge, icon, "upgrade-icon");
				VisualElement text = Ui.Div(_root, "upgrade-text");
				Ui.Text(text, name, "upgrade-name");
				_detail = Ui.Text(text, "", "upgrade-detail");
				VisualElement pips = Ui.Div(text, "pips");
				for (int index = 0; index < _pips.Length; index++)
					_pips[index] = Ui.Div(pips, "pip");

				_buy = Ui.Btn(_root, "btn-buy", buy);
				_price = Ui.Text(_buy, "", "buy-price");
			}

			internal void Set(UpgradeOffer offer, string unit)
			{
				bool max = offer.Level == DispatchSession.MaxUpgradeLevel;
				_detail.text = max ? $"{offer.Current}{unit}" : $"{offer.Current} to {offer.Next}{unit}";
				_price.text = max ? "MAX" : $"${offer.Price}";
				_buy.SetEnabled(offer.Available);
				_buy.EnableInClassList("maxed", max);
				for (int index = 0; index < _pips.Length; index++)
					_pips[index].EnableInClassList("filled", index < offer.Level);
			}

			internal void Locked(string reason)
			{
				_detail.text = reason;
				_price.text = "LOCKED";
				_buy.SetEnabled(false);
				_buy.RemoveFromClassList("maxed");
				foreach (VisualElement pip in _pips)
					pip.RemoveFromClassList("filled");
			}
		}
	}
}
