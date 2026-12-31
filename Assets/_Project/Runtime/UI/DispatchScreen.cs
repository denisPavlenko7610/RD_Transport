using System;
using System.Collections.Generic;
using RDTransport.Application;
using RDTransport.Core;
using UnityEngine.UIElements;

namespace RDTransport.UI
{
	public sealed class DispatchScreen
	{
		private static readonly string[] TabNames = { "Contracts", "Network", "Upgrades", "Trade" };
		private const int TradeTab = 3;
		private static readonly string[] TabIcons = { "package", "warehouse", "wrench", "boxes" };

		private readonly DispatchSession _session;
		private readonly VisualElement _root;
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
		private readonly DispatchTradePanel _trade;
		private readonly DispatchToasts _toasts = new();
		private readonly Button[] _tabs = new Button[TabNames.Length];
		private readonly VisualElement[] _pages = new VisualElement[TabNames.Length];
		private readonly List<OrderStatus> _statuses = new();
		private readonly int[] _waiting = new int[Region.Towns.Count];
		private VisualElement _quitSaveFailure;
		private Button _followButton;
		private int _town = Region.Home;
		private int _order = 0;
		private int _truck;
		private int _tab;

		public DispatchScreen(VisualElement root, DispatchSession session, Action save, Action<int> setSpeed,
			ThemeChoice theme = ThemeChoice.Automatic, Action<ThemeChoice> themeChanged = null)
		{
			_root = root;
			_session = session;
			_save = save;
			_theme = new DispatchTheme(root, theme);
			_themeChanged = themeChanged;

			VisualElement shell = Ui.Div(root, "shell");
			_top = new DispatchTopBar(session, save, setSpeed, theme, SetTheme, SendPrepaidDelivery);
			shell.Add(_top);

			VisualElement body = Ui.Div(shell, "body");
			VisualElement stage = Ui.Div(body, "stage");
			_map = new DispatchMap(session, SelectTown);
			_map.FollowingChanged += RefreshFollowButton;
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
			_trade = new DispatchTradePanel(session, SaveAndRefresh, _toasts);
			_pages[TradeTab] = _trade;
			foreach (VisualElement page in _pages)
			{
				page.AddToClassList("page");
				pages.Add(page);
			}

			for (int index = 0; index < session.Contracts.Count; index++)
				_statuses.Add(session.Status(index));

			_shop = new TruckShop(session, BuyTruck);
			root.Add(_shop);

			SelectTab(0);
		}

		/// <summary>Shows the splash used while the company loads. Returns the status line so callers can report failures.</summary>
		public static Label ShowSplash(VisualElement root, string message)
		{
			VisualElement splash = CreateSplash(root);
			return Ui.Text(splash, message, "splash-status");
		}

		public static void ShowSaveRecovery(VisualElement root, string message, Action retry, Action startNew)
		{
			VisualElement splash = CreateSplash(root);
			Ui.Text(splash, message, "splash-status");
			VisualElement actions = Ui.Div(splash, "splash-actions");
			Ui.Btn(actions, "btn-primary splash-action", retry).text = "Retry";
			Ui.Btn(actions, "btn-secondary splash-action", startNew).text = "Start a new company";
		}

		public static void ShowNewCompanyConfirmation(VisualElement root, Action confirm, Action cancel)
		{
			VisualElement splash = CreateSplash(root);
			Ui.Text(splash, "Move the damaged save and its backup to an archive folder and start a new company? The files will not be deleted.", "splash-status");
			VisualElement actions = Ui.Div(splash, "splash-actions");
			Ui.Btn(actions, "btn-primary splash-action", confirm).text = "Move aside and start new";
			Ui.Btn(actions, "btn-secondary splash-action", cancel).text = "Cancel";
		}

		public void ShowQuitSaveFailure(Action retry, Action leaveWithoutSaving)
		{
			CloseQuitSaveFailure();
			VisualElement backdrop = Ui.Div(_root, "quit-save-backdrop");
			VisualElement dialog = Ui.Div(backdrop, "quit-save-dialog");
			Ui.Text(dialog, "Could not save your company", "quit-save-title");
			Ui.Text(dialog, "Your latest changes could not be saved. Retry, or exit without them.", "quit-save-message");
			VisualElement actions = Ui.Div(dialog, "splash-actions");
			Ui.Btn(actions, "btn-primary splash-action", retry).text = "Retry";
			Ui.Btn(actions, "btn-secondary splash-action", leaveWithoutSaving).text = "Exit without saving";
			_quitSaveFailure = backdrop;
		}

		public void CloseQuitSaveFailure()
		{
			_quitSaveFailure?.RemoveFromHierarchy();
			_quitSaveFailure = null;
		}

		private static VisualElement CreateSplash(VisualElement root)
		{
			root.Clear();
			VisualElement splash = Ui.Div(root, "splash");
			VisualElement mark = Ui.Div(splash, "splash-mark");
			Ui.Icon(mark, "truck", "splash-icon");
			Ui.Text(splash, "RD TRANSPORT", "splash-name");
			return splash;
		}

		public void SaveStatus(string status) => _top.SetSaveStatus(status);

		/// <summary>Opens a side tab: 0 Contracts, 1 Network, 2 Upgrades, 3 Trade.</summary>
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
			foreach (Contract contract in _session.Contracts)
			{
				OrderStatus status = _session.Status(contract.Id);
				bool actionable = status != OrderStatus.Delivered && status != OrderStatus.InTransit && !_session.Expired(contract.Id);
				if (actionable)
					_waiting[_session.BoardTown(contract.Id)]++;
			}

			_map.Annotate(_waiting, _order >= 0 ? _session.Contracts[_order].Destination : -1);
			DispatchQuote quote = _contracts.Refresh(_town, _order, _truck);
			_network.Refresh(_town, _truck);
			_upgrades.Refresh(_town, _truck);
			DispatchQuote trade = _trade.Refresh(_truck);
			_map.ShowRoute(_town, _tab == TradeTab ? trade : quote);
			RefreshFollowButton();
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
			while (_statuses.Count < _session.Contracts.Count)
				_statuses.Add(OrderStatus.Offered);

			for (int index = 0; index < _statuses.Count; index++)
			{
				OrderStatus status = _session.Status(index);
				if (status == OrderStatus.Delivered && _statuses[index] != OrderStatus.Delivered)
					_toasts.Show("package-check", $"Delivered: {_session.Contracts[index].Cargo} (+${_session.Payout(index)})", "good");

				_statuses[index] = status;
			}

			while (_session.TryTakeSale(out TradeSale sale))
				_toasts.Show("coins", $"Sold {sale.Pallets} pallets in {Region.Towns[sale.Town].Name} (+${sale.Income})", "good");
		}

		private void SelectTab(int index)
		{
			for (int tab = 0; tab < _tabs.Length; tab++)
			{
				_tabs[tab].EnableInClassList("selected", tab == index);
				Ui.Show(_pages[tab], tab == index);
			}

			_tab = index;
			Refresh();
		}

		private void SelectTown(int town)
		{
			_town = town;
			_order = -1;
			if (_tab == TradeTab)
				_trade.SetDestination(town);

			Refresh();
		}

		private void SelectOrder(int order)
		{
			_order = order;
			Refresh();
		}

		private void SelectTruck(int truck)
		{
			if (!_map.IsFollowing(truck))
				_map.StopFollowing();

			_truck = truck;
			Refresh();
		}

		private void ToggleFollow()
		{
			if (_map.IsFollowing(_truck))
				_map.StopFollowing();
			else
				_map.Follow(_truck);

			RefreshFollowButton();
		}

		private void RefreshFollowButton()
		{
			if (_followButton == null)
				return;

			bool driving = _truck >= 0 && _truck < _session.TruckCount && _session.Truck(_truck).Driving;
			Ui.Show(_followButton, driving);
			_followButton.text = _map.IsFollowing(_truck) ? "Stop following" : "Follow vehicle";
		}

		private void BuyTruck(int type)
		{
			if (!_session.BuyTruck(type))
				return;

			_truck = _session.TruckCount - 1;
			_toasts.Show("truck", $"New vehicle: {Region.TruckTypes[type].Name}", "good");
			SaveAndRefresh();
		}

		private void SendPrepaidDelivery()
		{
			if (_session.SendPrepaidDelivery())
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

			_followButton = Ui.Btn(_map, "btn-primary map-control map-follow", ToggleFollow);
			_followButton.text = "Follow vehicle";
			Ui.Show(_followButton, false);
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

		internal static string TimeText(long tick) => $"D{DayClock.Day(tick)}  {DayClock.MinuteOfDay(tick) / 60:00}:{DayClock.MinuteOfDay(tick) % 60:00}";
	}
}
