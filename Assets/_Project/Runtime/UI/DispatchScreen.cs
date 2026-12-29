using System;
using RDTransport.Application;
using RDTransport.Core;
using UnityEngine.UIElements;

namespace RDTransport.UI
{
	public sealed class DispatchScreen
	{
		private static readonly string[] TabNames = { "Contracts", "Network", "Upgrades" };
		private static readonly string[] TabIcons = { "package", "warehouse", "wrench" };

		private readonly DispatchSession _session;
		private readonly Action _save;
		private readonly DispatchTheme _theme;
		private readonly Action<ThemeChoice> _themeChanged;
		private readonly DispatchTopBar _top;
		private readonly DispatchMap _map;
		private readonly DispatchFleetStrip _fleet;
		private readonly TruckShop _shop;
		private readonly DispatchContractPanel _contracts;
		private readonly DispatchNetworkPanel _network;
		private readonly DispatchUpgradePanel _upgrades;
		private readonly DispatchToasts _toasts = new();
		private readonly Button[] _tabs = new Button[TabNames.Length];
		private readonly VisualElement[] _pages = new VisualElement[TabNames.Length];
		private readonly OrderStatus[] _statuses = new OrderStatus[Region.Contracts.Count];
		private readonly int[] _waiting = new int[Region.Towns.Count];
		private int _town = Region.Home;
		private int _order = 0;
		private int _truck;

		public DispatchScreen(VisualElement root, DispatchSession session, Action save, Action<int> setSpeed,
			ThemeChoice theme = ThemeChoice.Automatic, Action<ThemeChoice> themeChanged = null)
		{
			_session = session;
			_save = save;
			_theme = new DispatchTheme(root, theme);
			_themeChanged = themeChanged;

			VisualElement shell = Ui.Div(root, "shell");
			_top = new DispatchTopBar(session, save, setSpeed, theme, SetTheme);
			shell.Add(_top);

			VisualElement body = Ui.Div(shell, "body");
			VisualElement stage = Ui.Div(body, "stage");
			_map = new DispatchMap(session, SelectTown);
			stage.Add(_map);
			BuildOverlays();
			_map.Add(_toasts);

			_fleet = new DispatchFleetStrip(session, SelectTruck, OpenShop);
			stage.Add(_fleet);

			VisualElement side = Ui.Div(body, "side");
			VisualElement tabs = Ui.Div(side, "tabs");
			for (int index = 0; index < TabNames.Length; index++)
			{
				int value = index;
				Button tab = Ui.Btn(tabs, "tab", () => SelectTab(value));
				Ui.Icon(tab, TabIcons[index], "tab-icon");
				Ui.Text(tab, TabNames[index], "tab-text");
				_tabs[index] = tab;
			}

			VisualElement pages = Ui.Div(side, "pages");
			_contracts = new DispatchContractPanel(session, SelectOrder, SaveAndRefresh, _toasts);
			_network = new DispatchNetworkPanel(session, SaveAndRefresh, _toasts);
			_upgrades = new DispatchUpgradePanel(session, SaveAndRefresh, _toasts);
			_pages[0] = _contracts;
			_pages[1] = _network;
			_pages[2] = _upgrades;
			foreach (VisualElement page in _pages)
			{
				page.AddToClassList("page");
				pages.Add(page);
			}

			for (int index = 0; index < _statuses.Length; index++)
				_statuses[index] = session.Status(index);

			_shop = new TruckShop(session, BuyTruck);
			root.Add(_shop);

			SelectTab(0);
			Refresh();
		}

		/// <summary>Shows the splash used while the company loads. Returns the status line so callers can report failures.</summary>
		public static Label ShowSplash(VisualElement root, string message)
		{
			VisualElement splash = Ui.Div(root, "splash");
			VisualElement mark = Ui.Div(splash, "splash-mark");
			Ui.Icon(mark, "truck", "splash-icon");
			Ui.Text(splash, "RD TRANSPORT", "splash-name");
			return Ui.Text(splash, message, "splash-status");
		}

		public void SaveStatus(string status) => _top.SetSaveStatus(status);

		/// <summary>Opens a side tab: 0 Contracts, 1 Network, 2 Upgrades.</summary>
		public void ShowTab(int index) => SelectTab(Math.Clamp(index, 0, TabNames.Length - 1));

		public void OpenShop() => _shop.Open();
		public void CloseShop() => _shop.Close();

		public void ShowTown(int town) => SelectTown(town);
		public void ShowOrder(int order) => SelectOrder(order);
		public void ShowTruck(int truck) => SelectTruck(truck);

		public void DrawVehicles(float fraction)
		{
			_map.Draw(fraction);
			_fleet.Draw(fraction);
		}

		public void Refresh()
		{
			if (_order >= 0 && _session.Status(_order) == OrderStatus.AtDepot)
				_town = _session.BoardTown(_order);

			AnnounceDeliveries();
			_theme.Apply(_session.Tick);
			_top.Refresh();
			_fleet.Refresh(_truck);
			_shop.Refresh();

			Array.Clear(_waiting, 0, _waiting.Length);
			foreach (Contract contract in Region.Contracts)
			{
				OrderStatus status = _session.Status(contract.Id);
				bool actionable = status != OrderStatus.Delivered && status != OrderStatus.InTransit && !_session.Expired(contract.Id);
				if (actionable)
					_waiting[_session.BoardTown(contract.Id)]++;
			}

			_map.Annotate(_waiting, _order >= 0 ? Region.Contracts[_order].Destination : -1);
			DispatchQuote quote = _contracts.Refresh(_town, _order, _truck);
			_network.Refresh(_town, _truck);
			_upgrades.Refresh(_town, _truck);
			_map.ShowRoute(_town, quote);
		}

		public void SetTheme(ThemeChoice choice)
		{
			_theme.Choice = choice;
			_theme.Apply(_session.Tick);
			_top.ShowTheme(choice);
			_themeChanged?.Invoke(choice);
		}

		private void AnnounceDeliveries()
		{
			for (int index = 0; index < _statuses.Length; index++)
			{
				OrderStatus status = _session.Status(index);
				if (status == OrderStatus.Delivered && _statuses[index] != OrderStatus.Delivered)
					_toasts.Show("package-check", $"Delivered: {Region.Contracts[index].Cargo} (+${_session.Payout(index)})", "good");

				_statuses[index] = status;
			}
		}

		private void SelectTab(int index)
		{
			for (int tab = 0; tab < _tabs.Length; tab++)
			{
				_tabs[tab].EnableInClassList("selected", tab == index);
				Ui.Show(_pages[tab], tab == index);
			}
		}

		private void SelectTown(int town)
		{
			_town = town;
			_order = -1;
			Refresh();
		}

		private void SelectOrder(int order)
		{
			_order = order;
			Refresh();
		}

		private void SelectTruck(int truck)
		{
			_truck = truck;
			Refresh();
		}

		private void BuyTruck(int type)
		{
			if (!_session.BuyTruck(type))
				return;

			_truck = _session.TruckCount - 1;
			_toasts.Show("truck", $"New vehicle: {Region.TruckTypes[type].Name}", "good");
			SaveAndRefresh();
		}

		private void SaveAndRefresh()
		{
			_save();
			Refresh();
		}

		private void BuildOverlays()
		{
			VisualElement title = Ui.Div(_map, "map-title");
			title.pickingMode = PickingMode.Ignore;
			Ui.Text(title, "Coastal Freight Region", "map-title-main");
			Ui.Text(title, "Select a town to see its contracts", "map-title-sub");

			VisualElement legend = Ui.Div(_map, "legend");
			legend.pickingMode = PickingMode.Ignore;
			LegendItem(legend, "swatch swatch-delivery", null, "Delivery");
			LegendItem(legend, "swatch swatch-pickup", null, "Empty pickup leg");
			LegendItem(legend, null, "warehouse", "Depot");
			LegendItem(legend, null, "snowflake", "Cold storage");
		}

		private static void LegendItem(VisualElement legend, string swatch, string icon, string text)
		{
			VisualElement item = Ui.Div(legend, "legend-item");
			item.pickingMode = PickingMode.Ignore;
			if (swatch != null)
				Ui.Div(item, swatch).pickingMode = PickingMode.Ignore;
			else
				Ui.Icon(item, icon, icon == "snowflake" ? "legend-icon legend-cold" : "legend-icon");

			Ui.Text(item, text, "legend-text");
		}

		internal static string TimeText(int tick) => $"D{DayClock.Day(tick)}  {DayClock.MinuteOfDay(tick) / 60:00}:{DayClock.MinuteOfDay(tick) % 60:00}";
	}
}
