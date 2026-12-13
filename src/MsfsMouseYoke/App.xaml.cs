using System.Windows;
using System.Windows.Threading;
using MsfsMouseYoke.Core.Settings;
using MsfsMouseYoke.Engine;
using MsfsMouseYoke.Native;
using MsfsMouseYoke.UI;
using MsfsMouseYoke.UI.Controls;
using MsfsMouseYoke.UI.ViewModels;

namespace MsfsMouseYoke;

public partial class App : Application
{
    // Two copies would fight over the same mouse buttons.
    private const string InstanceName = @"Local\MsfsMouseYoke.SingleInstance";
    // A second copy sets this to bring the first one to the front, then exits.
    private const string ShowSignalName = @"Local\MsfsMouseYoke.Show";

    private Mutex? _instance;
    private EventWaitHandle? _showSignal;
    private bool _timerPeriodSet;
    private ControlEngine? _engine;
    private SettingsSession? _session;
    private MainViewModel? _model;
    private MainWindow? _window;
    private HudWindow? _hud;
    private TrayIcon? _tray;
    private DispatcherTimer? _refresh;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _instance = new Mutex(initiallyOwned: true, InstanceName, out bool first);
        if (!first)
        {
            SignalRunningCopy();
            Shutdown();
            return;
        }
        _showSignal = new EventWaitHandle(false, EventResetMode.AutoReset, ShowSignalName);
        new Thread(WaitForShowSignal) { IsBackground = true, Name = "Show signal" }.Start();

        AppLog.Start();
        DispatcherUnhandledException += (_, args) =>
        {
            AppLog.Write("Unexpected error: " + args.Exception);
            args.Handled = true;
        };

        var store = new SettingsStore(SettingsStore.DefaultPath);
        var settings = store.Load();
        if (store.LoadError is { } error)
            AppLog.Write(error);

        // The engine thread waits for its next update with a timeout. At
        // the default 15.6 ms timer resolution a 16 ms wait often takes
        // 31 ms, which halves the update rate. Since Windows 10 2004 this
        // only affects this process.
        WinMm.timeBeginPeriod(1);
        _timerPeriodSet = true;

        _engine = new ControlEngine(settings);
        _engine.Start();
        _session = new SettingsSession(store, settings, _engine);
        _model = new MainViewModel(_session, _engine);
        BindingCapture.CaptureChanged += capturing => _engine.SetInputPaused(capturing);

        _window = new MainWindow(_model);
        _window.Closed += (_, _) => Shutdown();
        _window.HiddenToTray += (_, _) => _tray?.ShowHiddenHint();
        _tray = new TrayIcon(ShowMainWindow, () => _window.Close());
        _hud = new HudWindow();

        _refresh = new DispatcherTimer(DispatcherPriority.Render) { Interval = TimeSpan.FromMilliseconds(33) };
        _refresh.Tick += (_, _) => Refresh();
        _refresh.Start();

        bool startHidden = settings.StartMinimized && !settings.NeedsSetup;
        if (startHidden && settings.MinimizeToTray)
        {
            AppLog.Write("Started in the notification area.");
        }
        else
        {
            if (startHidden)
                _window.WindowState = WindowState.Minimized;
            _window.Show();
        }

        if (_engine.HookError is { } hookError)
        {
            MessageBox.Show(_window, hookError + " Mouse yoke cannot work without it.", "MSFS Mouse Yoke",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _refresh?.Stop();
        _session?.Flush();
        _engine?.Dispose();
        _tray?.Dispose();
        _hud?.Close();
        if (_timerPeriodSet)
            WinMm.timeEndPeriod(1);
        AppLog.Stop();
        _showSignal?.Dispose();
        _instance?.Dispose();
        base.OnExit(e);
    }

    private void Refresh()
    {
        var snap = _engine!.Snapshot;
        var settings = _session!.Current;
        // Skip the window while it is hidden; the indicator and tray still need updates.
        if (_window!.IsVisible && _window.WindowState != WindowState.Minimized)
            _model!.Live.Update(snap, settings);
        _hud!.Update(snap, settings);
        _tray!.SetActive(snap.YokeActive);
    }

    private void ShowMainWindow()
    {
        _model?.Live.Update(_engine!.Snapshot, _session!.Current);
        _window?.Restore();
    }

    private void WaitForShowSignal()
    {
        try
        {
            while (_showSignal!.WaitOne())
                Dispatcher.BeginInvoke(ShowMainWindow);
        }
        catch (ObjectDisposedException)
        {
            // The app is closing.
        }
    }

    private static void SignalRunningCopy()
    {
        try
        {
            using var signal = EventWaitHandle.OpenExisting(ShowSignalName);
            signal.Set();
        }
        catch (WaitHandleCannotBeOpenedException)
        {
            MessageBox.Show("MSFS Mouse Yoke is already running.", "MSFS Mouse Yoke",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }
}
