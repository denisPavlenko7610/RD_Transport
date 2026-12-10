using System;
using System.IO;
using System.Threading;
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
		private const float SecondsPerTick = 2f;
		private const int SaveInterval = 5;

		[SerializeField] private StyleSheet _styleSheet;

		private StartupPipeline _startup;
		private CompanySave _save;
		private DispatchSession _session;
		private DispatchScreen _screen;
		private PanelSettings _panel;
		private GameObject _panelObject;
		private float _elapsed;
		private int _speed = 1;
		private bool _ready;
		private bool _writing;
		private bool _writePending;
		private bool _quitting;
		private bool _quitAllowed;

		private async void Start()
		{
			CancellationToken token = destroyCancellationToken;
			VisualElement root = CreatePanel();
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
				_screen = new DispatchScreen(root, _session, QueueSave, SetSpeed);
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
			if (!_ready || _speed == 0 || _quitting)
				return;

			_elapsed += Time.unscaledDeltaTime * _speed;
			bool ticked = false;
			bool save = false;
			while (_elapsed >= SecondsPerTick)
			{
				_elapsed -= SecondsPerTick;
				ticked = true;
				save |= _session.Advance() || _session.Tick % SaveInterval == 0;
			}

			if (ticked)
				_screen.Refresh();

			_screen.DrawVehicles(_elapsed / SecondsPerTick);
			if (save)
				QueueSave();
		}

		private void SetSpeed(int speed)
		{
			if (!_quitting)
				_speed = speed;
		}

		private void OnApplicationPause(bool paused)
		{
			if (paused && _ready)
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
