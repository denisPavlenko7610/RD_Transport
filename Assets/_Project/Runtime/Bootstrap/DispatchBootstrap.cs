using System;
using System.IO;
using System.Threading;
using RD.Foundation;
using RD.Settings;
using RD.Startup;
using RDTransport.Application;
using RDTransport.Infrastructure;
using RDTransport.UI;
using UnityEngine;
using UnityEngine.UIElements;

namespace RDTransport.Bootstrap
{
	public sealed class DispatchBootstrap : MonoBehaviour
	{
		private const int SaveInterval = 5;
		private const float SuspendTimeoutSeconds = 2f;

		private static readonly SettingKey<ThemeChoice> ThemeSetting = SettingKey.Enum("ui.theme", ThemeChoice.Automatic);

		[SerializeField] private StyleSheet _styleSheet;

		private StartupPipeline _startup;
		private SettingsService _settings;
		private SafeAreaPadding _safeArea;
		private CompanySave _save;
		private DispatchSession _session;
		private DispatchScreen _screen;
		private PanelSettings _panel;
		private GameObject _panelObject;
		private readonly SimulationClock _clock = new();
		private bool _ready;
		private bool _writing;
		private bool _writePending;
		private bool _quitting;
		private bool _quitAllowed;

		private async void Start()
		{
			CancellationToken token = destroyCancellationToken;
			_settings = new SettingsService(new PlayerPrefsKeyValueStore("rd-transport."));
			VisualElement root = CreatePanel();
			_safeArea = new SafeAreaPadding(root);
			Label loading = DispatchScreen.ShowSplash(root, "Loading company…");

			try
			{
				_save = new CompanySave(Path.Combine(UnityEngine.Application.persistentDataPath, "Dispatch"));
				LoadCompany load = new(_save);
				_startup = new StartupPipeline(new[] { load });
				await _startup.StartAsync(token);
				token.ThrowIfCancellationRequested();

				_session = load.Session;
				root.Clear();
				_screen = new DispatchScreen(root, _session, QueueSave, SetSpeed,
					_settings.Get(ThemeSetting), SetTheme);
				_ready = true;
				UnityEngine.Application.wantsToQuit += OnWantsToQuit;
				QueueSave();
			}
			catch (OperationCanceledException) when (token.IsCancellationRequested)
			{
			}
			catch (Exception exception)
			{
				Debug.LogException(exception);
				loading.text = "The company could not be loaded. Reopen the dispatch scene to retry. The save was kept.";
			}
		}

		private VisualElement CreatePanel()
		{
			_panel = ScriptableObject.CreateInstance<PanelSettings>();
			_panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
			_panel.referenceResolution = new Vector2Int(1280, 720);
			_panel.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
			_panel.match = 0.5f;
			_panel.themeStyleSheet = Resources.Load<ThemeStyleSheet>("DispatchTheme");

			_panelObject = new GameObject("Dispatch UI");
			_panelObject.SetActive(false);
			_panelObject.transform.SetParent(transform, false);
			UIDocument document = _panelObject.AddComponent<UIDocument>();
			document.panelSettings = _panel;
			_panelObject.SetActive(true);

			VisualElement root = document.rootVisualElement;
			root.AddToClassList("dispatch");
			if (_styleSheet != null)
				root.styleSheets.Add(_styleSheet);

			return root;
		}

		private void Update()
		{
			if (!_ready || _clock.Speed == 0 || _quitting)
				return;

			_clock.AddFrame(Time.unscaledDeltaTime);
			bool ticked = false;
			bool save = false;
			while (_clock.TakeTick())
			{
				ticked = true;
				save |= _session.Advance() || _session.Tick % SaveInterval == 0;
			}

			if (ticked)
				_screen.Refresh();

			_screen.DrawVehicles(_clock.TickProgress);
			if (save)
				QueueSave();
		}

		private void SetSpeed(int speed)
		{
			if (!_quitting)
				_clock.Speed = speed;
		}

		private void SetTheme(ThemeChoice theme)
		{
			_settings.Set(ThemeSetting, theme);
			_settings.Flush();
		}

		private void OnApplicationPause(bool paused)
		{
			if (!paused || !_ready)
				return;

			try
			{
				if (!_save.WriteBeforeSuspend(_session.Capture(), TimeSpan.FromSeconds(SuspendTimeoutSeconds)))
					Debug.LogWarning("The company save did not finish before the app was suspended.");
			}
			catch (Exception exception)
			{
				Debug.LogException(exception);
			}

			QueueSave();
		}

		private bool OnWantsToQuit()
		{
			if (_quitAllowed)
				return true;

			if (!_quitting)
			{
				_quitting = true;
				QueueSave();
			}

			return false;
		}

		private async void QueueSave()
		{
			_writePending = true;
			if (_writing)
				return;

			_writing = true;
			CancellationToken token = destroyCancellationToken;
			try
			{
				while (_writePending)
				{
					_writePending = false;
					_screen.SaveStatus("Saving…");
					await _save.WriteAsync(_session.Capture(), token);
					token.ThrowIfCancellationRequested();
					_screen.SaveStatus("Saved locally");
				}

				if (_quitting)
				{
					await _startup.StopAsync(token);
					_quitAllowed = true;
					UnityEngine.Application.Quit();
				}
			}
			catch (OperationCanceledException) when (token.IsCancellationRequested)
			{
			}
			catch (Exception exception)
			{
				Debug.LogException(exception);
				_quitting = false;
				_screen.SaveStatus("Save failed · retry with Save now");
			}
			finally
			{
				_writing = false;
			}
		}

		private void OnDestroy()
		{
			UnityEngine.Application.wantsToQuit -= OnWantsToQuit;
			_safeArea?.Dispose();
			if (_panelObject != null)
				Destroy(_panelObject);

			if (_panel != null)
				Destroy(_panel);
		}

		private sealed class LoadCompany : IStartupStep
		{
			private readonly CompanySave _save;
			public string Id => "company";
			public DispatchSession Session { get; private set; }

			public LoadCompany(CompanySave save)
			{
				_save = save;
			}

			public async Awaitable StartAsync(CancellationToken cancellationToken = default)
			{
				CompanySnapshot snapshot = await _save.LoadAsync(cancellationToken);
				Session = new DispatchSession(snapshot);
			}
		}
	}
}
