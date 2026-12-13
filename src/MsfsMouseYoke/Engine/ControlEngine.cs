using System.Collections.Concurrent;
using System.ComponentModel;
using System.Diagnostics;
using MsfsMouseYoke.Core.Control;
using MsfsMouseYoke.Core.Input;
using MsfsMouseYoke.Core.Settings;
using MsfsMouseYoke.Core.Sim;
using MsfsMouseYoke.Input;
using MsfsMouseYoke.Sim;
using static MsfsMouseYoke.Native.User32;

namespace MsfsMouseYoke.Engine;

/// <summary>
/// Runs the input hooks, SimConnect and the flight controller on a thread of
/// their own. Low-level hooks are called on the thread that installed them,
/// and Windows holds up mouse movement on the whole desktop until the hook
/// returns, so this thread must never wait on the UI. The UI reads
/// <see cref="Snapshot"/> and sends changes through the public methods,
/// which queue work for this thread.
/// </summary>
internal sealed class ControlEngine : IDisposable
{
    private const uint WakeMessage = WM_APP + 1;
    private const double MaxStepSeconds = 0.1;

    private readonly ConcurrentQueue<Action> _commands = new();
    private readonly ManualResetEventSlim _ready = new();
    private readonly Thread _thread;
    private readonly SimWindowTracker _tracker = new();
    private readonly SystemCursor _cursor = new();
    private readonly LowLevelHooks _hooks = new();
    private uint _threadId;
    private volatile bool _stopping;
    private volatile EngineSnapshot _snapshot = EngineSnapshot.Starting;

    // Everything below is only touched on the engine thread.
    private AppSettings _settings;
    private ISimLink _sim = null!;
    private FlightController _flight = null!;
    private ButtonActionRunner _actions = null!;
    private InputRouter _router = null!;
    private bool _testMode;
    private bool _wasActive;

    public ControlEngine(AppSettings settings)
    {
        _settings = settings.Clone();
        _thread = new Thread(Run)
        {
            Name = "Control engine",
            IsBackground = true,
            // Mouse movement waits on this thread, so it should not queue behind other work.
            Priority = ThreadPriority.AboveNormal,
        };
    }

    public EngineSnapshot Snapshot => _snapshot;

    /// <summary>Where SimConnect.dll was found, for the UI. Set before <see cref="Start"/> returns.</summary>
    public string SimConnectSource { get; private set; } = "";

    /// <summary>Set if the input hooks could not be installed. Nothing works without them.</summary>
    public string? HookError { get; private set; }

    public void Start()
    {
        _thread.Start();
        _ready.Wait();
    }

    /// <summary>Takes a copy, so the caller can keep editing its own.</summary>
    public void ApplySettings(AppSettings settings)
    {
        var copy = settings.Clone();
        Post(() => Apply(copy));
    }

    public void SetTestMode(bool on) => Post(() => SwitchMode(on));

    public void CenterControls() => Post(() => _flight.CenterControls());

    /// <summary>Stop reacting to input, for example while the UI waits for a button press to record.</summary>
    public void SetInputPaused(bool paused) => Post(() => _router.Suspended = paused);

    public void Dispose()
    {
        if (_stopping)
            return;
        _stopping = true;
        if (_thread.IsAlive)
        {
            PostThreadMessageW(_threadId, WakeMessage, IntPtr.Zero, IntPtr.Zero);
            _thread.Join(TimeSpan.FromSeconds(2));
        }
    }

    private void Post(Action command)
    {
        _commands.Enqueue(command);
        PostThreadMessageW(_threadId, WakeMessage, IntPtr.Zero, IntPtr.Zero);
    }

    private void Run()
    {
        _threadId = GetCurrentThreadId();
        // Makes Windows create this thread's message queue now, so messages
        // posted before the loop starts are not lost.
        PeekMessageW(out _, IntPtr.Zero, 0, 0, PM_NOREMOVE);

        try
        {
            SimConnectLibrary.Register(_settings.SimConnectPath);
            string? dll = SimConnectLibrary.Find();
            if (SimConnectLibrary.BundledError is { } bundledError)
                AppLog.Write("Could not unpack the built-in SimConnect.dll: " + bundledError);
            SimConnectSource = SimConnectLibrary.Describe(dll);
            AppLog.Write("SimConnect.dll: " + SimConnectSource);

            BuildPipeline(testMode: false);
            _hooks.MouseButtonHandler = (button, down, mods) => _router.OnMouseButton(button, down, mods);
            _hooks.WheelHandler = delta => _router.OnWheel(delta);
            _hooks.KeyHandler = (vk, down, mods) => _router.OnKey(vk, down, mods);
            _hooks.MouseMoveHandler = OnMouseMove;
            _hooks.HandlerFailed += (_, ex) => AppLog.Write("Input handler error: " + ex.Message);
            try
            {
                _hooks.Install();
            }
            catch (Win32Exception ex)
            {
                HookError = ex.Message;
                AppLog.Write(ex.Message);
            }
        }
        finally
        {
            _ready.Set();
        }

        Loop();

        _flight.Deactivate();
        _hooks.Dispose();
        TearDownPipeline();
    }

    private void Loop()
    {
        var clock = Stopwatch.StartNew();
        double lastTick = 0;
        double nextTick = 0;

        while (!_stopping)
        {
            double now = clock.Elapsed.TotalSeconds;
            uint waitMs = nextTick > now ? (uint)Math.Ceiling((nextTick - now) * 1000) : 0;
            // Wakes for posted commands and for the hooks, which Windows
            // delivers while this thread looks at its messages.
            MsgWaitForMultipleObjectsEx(0, IntPtr.Zero, waitMs, QS_ALLINPUT, MWMO_INPUTAVAILABLE);

            while (PeekMessageW(out MSG msg, IntPtr.Zero, 0, 0, PM_REMOVE))
            {
                TranslateMessage(in msg);
                DispatchMessageW(in msg);
            }
            while (_commands.TryDequeue(out var command))
                Guarded(command);

            now = clock.Elapsed.TotalSeconds;
            if (now < nextTick)
                continue;

            double dt = Math.Min(now - lastTick, MaxStepSeconds);
            lastTick = now;
            Guarded(() => Tick(dt));

            double period = 1.0 / _settings.UpdateRateHz;
            nextTick += period;
            if (nextTick < now)
                nextTick = now + period;
        }
    }

    private static void Guarded(Action action)
    {
        try
        {
            action();
        }
        catch (Exception ex)
        {
            AppLog.Write("Unexpected error: " + ex);
        }
    }

    private void Tick(double dt)
    {
        _sim.Poll();
        _router.Tick();
        _flight.Tick(dt);
        _actions.Tick(dt);

        if (_flight.YokeActive != _wasActive)
        {
            _wasActive = _flight.YokeActive;
            AppLog.Write(_wasActive ? "Mouse yoke on" : "Mouse yoke off");
            if (_settings.SoundCues)
                ToneCues.Play(_wasActive);
        }

        _snapshot = new EngineSnapshot
        {
            Connected = _sim.IsConnected,
            SimStatus = _sim.StatusText,
            TestMode = _testMode,
            YokeActive = _flight.YokeActive,
            RudderHeld = _flight.RudderHeld,
            Roll = _flight.Yoke.Roll,
            Pitch = _flight.Yoke.Pitch,
            Rudder = _flight.Rudder,
            Throttle = _flight.Throttle,
            Area = _flight.ActiveArea,
            SimFullscreen = !_testMode && _tracker.IsSimFullscreen(),
        };
    }

    /// <summary>
    /// Mouse hook callback for every movement on the desktop, so it returns
    /// at once unless relative mode is flying.
    /// </summary>
    private bool OnMouseMove(int x, int y, bool injected)
    {
        if (!_flight.CapturesMovement)
            return false;

        // Moving the cursor from code can come back through the hook.
        if (injected && _cursor.LastSet is { } set && set.X == x && set.Y == y)
            return false;

        // The cursor has not moved yet, so this is where it is now.
        var current = _cursor.GetPosition();
        return _router.OnMouseMove(x - current.X, y - current.Y);
    }

    private void Apply(AppSettings settings)
    {
        if (settings.SimConnectPath != _settings.SimConnectPath)
            AppLog.Write("The new SimConnect.dll location is used after a restart.");
        _settings = settings;
        _flight.ApplySettings(settings);
        _router.ApplySettings(settings);
    }

    private void SwitchMode(bool testMode)
    {
        if (testMode == _testMode)
            return;
        TearDownPipeline();
        BuildPipeline(testMode);
        AppLog.Write(testMode
            ? "Test mode on. Nothing is sent to a simulator, and mouse yoke works over any window."
            : "Test mode off.");
    }

    private void BuildPipeline(bool testMode)
    {
        _testMode = testMode;
        _sim = testMode ? new TestModeLink() : new SimConnectLink();
        _sim.Message += OnSimMessage;
        _sim.StatusChanged += OnSimStatusChanged;

        _flight = new FlightController(_sim, _cursor, GetArea, _settings);
        _actions = new ButtonActionRunner(_sim, action => _flight.RunAppAction(action));
        _router = new InputRouter(_flight, _actions, _tracker.IsSimFocused, _settings) { IgnoreFocus = testMode };
        _router.FocusLost += (_, _) => AppLog.Write("Mouse yoke switched off because the simulator lost focus.");
    }

    private void TearDownPipeline()
    {
        _flight.Deactivate();
        _flight.Dispose();
        _sim.Message -= OnSimMessage;
        _sim.StatusChanged -= OnSimStatusChanged;
        // _wasActive is left alone so the next tick reports the switch off.
        _sim.Dispose();
    }

    /// <summary>
    /// The simulator window when it is in front, otherwise the monitor the
    /// cursor is on (used in test mode or with the focus check turned off).
    /// </summary>
    private ScreenRect GetArea()
    {
        if (!_testMode && _tracker.GetSimArea() is { } simArea)
            return simArea;
        return SystemCursor.MonitorAt(_cursor.GetPosition());
    }

    private void OnSimStatusChanged(object? sender, EventArgs e) => AppLog.Write(_sim.StatusText);

    private void OnSimMessage(object? sender, string message) => AppLog.Write(message);
}
