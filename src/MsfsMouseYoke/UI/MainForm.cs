using System.ComponentModel;
using System.Diagnostics;
using MsfsMouseYoke.Core.Control;
using MsfsMouseYoke.Core.Input;
using MsfsMouseYoke.Core.Settings;
using MsfsMouseYoke.Core.Sim;
using MsfsMouseYoke.Input;
using MsfsMouseYoke.Sim;

namespace MsfsMouseYoke.UI;

internal sealed class MainForm : Form
{
    private const int MaxLogLines = 300;
    private const double UiRefreshSeconds = 0.1;

    private readonly SettingsStore _store;
    private readonly SimWindowTracker _tracker = new();
    private readonly SystemCursor _cursor = new();
    private readonly LowLevelHooks _hooks = new();
    private readonly System.Windows.Forms.Timer _timer = new();
    private readonly Stopwatch _clock = new();

    private readonly Label _simStatus = new() { AutoSize = true, Margin = new Padding(0, 3, 0, 3) };
    private readonly Label _yokeStatus = new() { AutoSize = true, Margin = new Padding(0, 3, 0, 3) };
    private readonly Button _settingsButton = new() { Text = "Settings...", AutoSize = true };
    private readonly Label _hint = new() { AutoSize = true, ForeColor = SystemColors.GrayText };
    private readonly AxisBar _aileronsBar = new() { Caption = "Ailerons", Dock = DockStyle.Top };
    private readonly AxisBar _elevatorBar = new() { Caption = "Elevator (pull +)", Dock = DockStyle.Top };
    private readonly AxisBar _rudderBar = new() { Caption = "Rudder", Dock = DockStyle.Top };
    private readonly AxisBar _throttleBar = new() { Caption = "Throttle", OneSided = true, Dock = DockStyle.Top };
    private readonly CheckBox _testMode = new() { Text = "Test mode (no simulator)", AutoSize = true };
    private readonly Button _centerButton = new() { Text = "Center controls", AutoSize = true };
    private readonly ListBox _log = new() { Dock = DockStyle.Fill, IntegralHeight = false, HorizontalScrollbar = true };
    private readonly OverlayForm _overlay = new();
    private readonly NotifyIcon _tray = new();
    private readonly Icon? _icon = LoadIcon();

    private AppSettings _settings;
    private ISimLink _sim = null!;
    private FlightController _flight = null!;
    private ButtonActionRunner _actions = null!;
    private InputRouter _router = null!;
    private double _lastTick;
    private double _sinceUiRefresh;
    private bool _wasActive;

    public MainForm(SettingsStore store, AppSettings settings)
    {
        _store = store;
        _settings = settings;

        Text = "MSFS Mouse Yoke";
        ClientSize = new Size(520, 520);
        MinimumSize = new Size(440, 420);
        StartPosition = FormStartPosition.CenterScreen;
        Font = SystemFonts.MessageBoxFont ?? Font;
        if (_icon is not null)
            Icon = _icon;

        BuildLayout();
        BuildTray();

        AppLog.LineWritten += OnLogLine;
        _testMode.CheckedChanged += (_, _) => SwitchMode();
        _centerButton.Click += (_, _) => _flight.CenterControls();
        _settingsButton.Click += (_, _) => OpenSettings();

        _hooks.MouseButtonHandler = (button, down, mods) => _router.OnMouseButton(button, down, mods);
        _hooks.WheelHandler = delta => _router.OnWheel(delta);
        _hooks.KeyHandler = (vk, down, mods) => _router.OnKey(vk, down, mods);
        _hooks.HandlerFailed += (_, ex) => AppLog.Write("Input handler error: " + ex.Message);

        _timer.Tick += (_, _) => OnTick();
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);

        SimConnectLibrary.Register(_settings.SimConnectPath);
        string? dll = SimConnectLibrary.Find();
        if (SimConnectLibrary.BundledError is { } bundledError)
            AppLog.Write("Could not unpack the built-in SimConnect.dll: " + bundledError);
        AppLog.Write("SimConnect.dll: " + SimConnectLibrary.Describe(dll));

        BuildPipeline(testMode: false);

        try
        {
            _hooks.Install();
        }
        catch (Win32Exception ex)
        {
            AppLog.Write(ex.Message);
            MessageBox.Show(this, ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        _clock.Start();
        _timer.Interval = Math.Max(1, 1000 / _settings.UpdateRateHz);
        _timer.Start();
        RefreshUi();
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        if (_settings.NeedsSetup)
            RunFirstSetup();
        else if (_settings.StartMinimized)
            WindowState = FormWindowState.Minimized;
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (WindowState == FormWindowState.Minimized && _settings.MinimizeToTray)
            Hide();
    }

    private void RunFirstSetup()
    {
        _router.Suspended = true;
        try
        {
            using var dialog = new FirstRunForm(_settings);
            if (dialog.ShowDialog(this) == DialogResult.OK)
            {
                ApplySettings(dialog.Result);
                AppLog.Write($"Ready. Focus the simulator and press {_settings.Activation.Describe()} to fly with the mouse.");
            }
            else
            {
                AppLog.Write("No activation button is set yet. Open Settings to pick one.");
            }
        }
        finally
        {
            _router.Suspended = false;
        }
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _timer.Stop();
        _hooks.Dispose();
        _overlay.Dispose();
        _tray.Visible = false;
        _tray.Dispose();
        _icon?.Dispose();
        TearDownPipeline();
        AppLog.LineWritten -= OnLogLine;
        base.OnFormClosed(e);
    }

    private static Icon? LoadIcon()
    {
        string? exe = Environment.ProcessPath;
        return exe is null ? null : Icon.ExtractAssociatedIcon(exe);
    }

    private void BuildTray()
    {
        _tray.Icon = _icon ?? SystemIcons.Application;
        _tray.Text = Text;
        var menu = new ContextMenuStrip();
        menu.Items.Add("Show", null, (_, _) => RestoreFromTray());
        menu.Items.Add("Settings...", null, (_, _) => { RestoreFromTray(); OpenSettings(); });
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Exit", null, (_, _) => Close());
        _tray.ContextMenuStrip = menu;
        _tray.DoubleClick += (_, _) => RestoreFromTray();
        _tray.Visible = true;
    }

    private void RestoreFromTray()
    {
        Show();
        if (WindowState == FormWindowState.Minimized)
            WindowState = FormWindowState.Normal;
        Activate();
    }

    private void BuildLayout()
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 5,
            Padding = new Padding(10),
        };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var status = new TableLayoutPanel { AutoSize = true, ColumnCount = 2, Dock = DockStyle.Top };
        status.Controls.Add(new Label { Text = "Simulator:", AutoSize = true, Margin = new Padding(0, 3, 8, 3) }, 0, 0);
        status.Controls.Add(_simStatus, 1, 0);
        status.Controls.Add(new Label { Text = "Mouse yoke:", AutoSize = true, Margin = new Padding(0, 3, 8, 3) }, 0, 1);
        status.Controls.Add(_yokeStatus, 1, 1);
        root.Controls.Add(status);
        root.Controls.Add(_hint);

        var controls = new GroupBox { Text = "Controls sent to the simulator", Dock = DockStyle.Top, Height = 140, Padding = new Padding(8) };
        // Docked controls stack in reverse order of adding.
        controls.Controls.Add(_throttleBar);
        controls.Controls.Add(new Panel { Height = 6, Dock = DockStyle.Top });
        controls.Controls.Add(_rudderBar);
        controls.Controls.Add(new Panel { Height = 6, Dock = DockStyle.Top });
        controls.Controls.Add(_elevatorBar);
        controls.Controls.Add(new Panel { Height = 6, Dock = DockStyle.Top });
        controls.Controls.Add(_aileronsBar);
        root.Controls.Add(controls);

        var buttons = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Top, WrapContents = true };
        buttons.Controls.Add(_settingsButton);
        buttons.Controls.Add(_centerButton);
        _testMode.Margin = new Padding(12, 7, 3, 3);
        buttons.Controls.Add(_testMode);
        root.Controls.Add(buttons);

        var logBox = new GroupBox { Text = "Log", Dock = DockStyle.Fill, Padding = new Padding(8) };
        logBox.Controls.Add(_log);
        root.Controls.Add(logBox);

        Controls.Add(root);
    }

    private void BuildPipeline(bool testMode)
    {
        _sim = testMode ? new TestModeLink() : new SimConnectLink();
        _sim.Message += OnSimMessage;
        _sim.StatusChanged += OnSimStatusChanged;

        _flight = new FlightController(_sim, _cursor, GetArea, _settings);
        _flight.StateChanged += OnFlightStateChanged;
        _actions = new ButtonActionRunner(_sim, action => _flight.RunAppAction(action));
        _router = new InputRouter(_flight, _actions, _tracker.IsSimFocused, _settings) { IgnoreFocus = testMode };
        _router.FocusLost += (_, _) => AppLog.Write("Mouse yoke switched off because the simulator lost focus.");
    }

    private void TearDownPipeline()
    {
        if (_sim is null)
            return;
        _flight.Deactivate();
        _flight.StateChanged -= OnFlightStateChanged;
        _flight.Dispose();
        _sim.Message -= OnSimMessage;
        _sim.StatusChanged -= OnSimStatusChanged;
        _sim.Dispose();
    }

    private void OpenSettings()
    {
        // Pause input so capturing a button in the dialog does not also act on it.
        _router.Suspended = true;
        try
        {
            using var dialog = new SettingsForm(_settings);
            if (dialog.ShowDialog(this) != DialogResult.OK)
                return;
            ApplySettings(dialog.Result);
        }
        finally
        {
            _router.Suspended = false;
        }
    }

    private void ApplySettings(AppSettings settings)
    {
        bool pathChanged = settings.SimConnectPath != _settings.SimConnectPath;
        _settings = settings;
        try
        {
            _store.Save(settings);
            AppLog.Write("Settings saved.");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            AppLog.Write("Could not save settings: " + ex.Message);
        }

        _flight.ApplySettings(settings);
        _router.ApplySettings(settings);
        _timer.Interval = Math.Max(1, 1000 / settings.UpdateRateHz);
        if (pathChanged)
            AppLog.Write("The new SimConnect.dll location is used after a restart.");
        RefreshUi();
    }

    private void SwitchMode()
    {
        TearDownPipeline();
        BuildPipeline(_testMode.Checked);
        AppLog.Write(_testMode.Checked
            ? "Test mode on. Controls go nowhere, and mouse yoke works outside the simulator."
            : "Test mode off.");
        RefreshUi();
    }

    /// <summary>
    /// The simulator window when it is in front, otherwise the monitor the
    /// cursor is on (used in test mode or with the focus check turned off).
    /// </summary>
    private ScreenRect GetArea()
    {
        if (!_testMode.Checked && _tracker.GetSimArea() is { } simArea)
            return simArea;
        var bounds = Screen.FromPoint(Cursor.Position).Bounds;
        return new ScreenRect(bounds.X, bounds.Y, bounds.Width, bounds.Height);
    }

    private void OnTick()
    {
        double now = _clock.Elapsed.TotalSeconds;
        // A long stall (window dragged, machine asleep) should not fling the rudder to center at once.
        double dt = Math.Min(now - _lastTick, 0.1);
        _lastTick = now;

        _sim.Poll();
        _router.Tick();
        _flight.Tick(dt);
        _actions.Tick(dt);

        _sinceUiRefresh += dt;
        if (_sinceUiRefresh >= UiRefreshSeconds)
        {
            _sinceUiRefresh = 0;
            RefreshUi();
        }
    }

    private void RefreshUi()
    {
        _simStatus.Text = _sim.StatusText;
        _simStatus.ForeColor = _sim.IsConnected ? Color.ForestGreen : SystemColors.ControlText;

        _yokeStatus.Text = !_flight.YokeActive ? "Off" : _flight.RudderHeld ? "On, steering rudder" : "On";
        _yokeStatus.ForeColor = _flight.YokeActive ? Color.ForestGreen : SystemColors.ControlText;
        _tray.Text = _flight.YokeActive ? "MSFS Mouse Yoke: on" : "MSFS Mouse Yoke: off";

        _hint.Text = _settings.NeedsSetup
            ? "Pick an activation button to start."
            : $"{_settings.Activation.Describe()} turns mouse yoke on and off.";

        _aileronsBar.Value = _flight.Yoke.Roll;
        _elevatorBar.Value = _flight.Yoke.Pitch;
        _rudderBar.Value = _flight.Rudder;
        _throttleBar.Value = _flight.Throttle;
        _rudderBar.Dimmed = !_settings.Rudder.Enabled;
        _throttleBar.Dimmed = !_settings.Throttle.Enabled;

        _overlay.UpdateFrom(_flight, _settings.Indicator != IndicatorMode.Off, _settings.Throttle.Enabled);
    }

    private void OnFlightStateChanged(object? sender, EventArgs e)
    {
        if (_flight.YokeActive != _wasActive)
        {
            _wasActive = _flight.YokeActive;
            AppLog.Write(_wasActive ? "Mouse yoke on" : "Mouse yoke off");
        }
        RefreshUi();
    }

    private void OnSimStatusChanged(object? sender, EventArgs e)
    {
        AppLog.Write(_sim.StatusText);
        RefreshUi();
    }

    private void OnSimMessage(object? sender, string message) => AppLog.Write(message);

    private void OnLogLine(string line)
    {
        if (InvokeRequired)
        {
            BeginInvoke(() => OnLogLine(line));
            return;
        }
        _log.Items.Add(line);
        while (_log.Items.Count > MaxLogLines)
            _log.Items.RemoveAt(0);
        _log.TopIndex = Math.Max(0, _log.Items.Count - 1);
    }
}
