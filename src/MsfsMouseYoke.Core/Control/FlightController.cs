using MsfsMouseYoke.Core.Settings;
using MsfsMouseYoke.Core.Sim;

namespace MsfsMouseYoke.Core.Control;

/// <summary>
/// Turns cursor position or mouse movement, rudder button and scroll wheel
/// into control inputs and sends them to the simulator. <see cref="Tick"/>
/// plays the part of the flight loop callback in BetterMouseYoke.
/// </summary>
public sealed class FlightController : IDisposable
{
    /// <summary>
    /// After the wheel moves the throttle, positions reported by the
    /// simulator are ignored for this long. Its reports arrive once a second
    /// and would otherwise pull the lever back to an older value.
    /// </summary>
    public const double ThrottleSyncHoldoffSeconds = 1.5;

    private readonly ISimLink _sim;
    private readonly ICursor _cursor;
    private readonly Func<ScreenRect> _areaProvider;
    private readonly RudderController _rudder;
    private readonly ThrottleController _throttle;
    private readonly Dictionary<SimAxis, int> _lastSent = new();
    private AppSettings _settings;
    private YokeDeflection _yoke;
    private ScreenRect _area;
    private double _clock;
    private double _lastWheelAt = double.NegativeInfinity;

    // Relative mode only.
    private StickPosition _stick;
    private CursorPoint _cursorBeforeActivate;
    private int _rudderTravel;

    public FlightController(ISimLink sim, ICursor cursor, Func<ScreenRect> areaProvider, AppSettings settings)
    {
        _sim = sim;
        _cursor = cursor;
        _areaProvider = areaProvider;
        _settings = settings;
        _rudder = new RudderController(settings.Rudder);
        _throttle = new ThrottleController(settings.Throttle);
        _sim.ThrottleReported += OnSimThrottle;
        _sim.StatusChanged += OnSimStatusChanged;
    }

    /// <summary>Raised when mouse yoke or rudder mode turns on or off, or the controls are centered.</summary>
    public event EventHandler? StateChanged;

    public bool YokeActive { get; private set; }

    public bool RudderHeld => _rudder.Holding;

    /// <summary>
    /// True while mouse movement should go to <see cref="OnMouseMove"/>
    /// and be kept from moving the cursor.
    /// </summary>
    public bool CapturesMovement => YokeActive && Relative;

    public YokeDeflection Yoke => _yoke;

    /// <summary>Rudder as sent to the simulator, -1 (left) to 1 (right).</summary>
    public double Rudder => _settings.Rudder.Invert ? -_rudder.Deflection : _rudder.Deflection;

    public double Throttle => _throttle.Position;

    /// <summary>The screen area the cursor maps onto, captured when mouse yoke was switched on.</summary>
    public ScreenRect ActiveArea => _area;

    public CursorPoint RudderAnchor => _rudder.Anchor;

    public AppSettings Settings => _settings;

    private bool Relative => _settings.MouseMode == MouseMode.Relative;

    /// <summary>
    /// Switches mouse yoke on. Returns false if there is no screen area to
    /// map the cursor onto.
    /// </summary>
    public bool Activate()
    {
        if (YokeActive)
            return true;

        // Like the X-Plane plugin, take the area size when switching on,
        // since the window may have been moved or resized since last time.
        var area = _areaProvider();
        if (area.IsEmpty)
            return false;
        _area = area;

        if (Relative)
        {
            // Carry on from the last position sent, and park the cursor in
            // the middle so a screen edge never stops the mouse from moving.
            _stick = YokeMapper.ToStick(_yoke, _settings.Yoke);
            _cursorBeforeActivate = _cursor.GetPosition();
            _cursor.SetPosition(new CursorPoint((int)area.CenterX, (int)area.CenterY));
        }
        else if (_settings.AlignCursorOnActivate)
        {
            // BetterMouseYoke reads the yoke position back from the sim here.
            // The last position sent from this app works just as well and does
            // not depend on how each aircraft reports its yoke.
            _cursor.SetPosition(YokeMapper.ToCursor(_yoke, _area, _settings.Yoke));
        }

        YokeActive = true;
        OnStateChanged();
        return true;
    }

    public void Deactivate()
    {
        if (!YokeActive)
            return;

        var rudderAnchor = _rudder.Holding ? _rudder.End() : (CursorPoint?)null;

        // Cleared before the cursor moves, so the move is not taken as
        // mouse input.
        YokeActive = false;
        if (Relative)
            _cursor.SetPosition(_cursorBeforeActivate);
        else if (rudderAnchor is { } anchor)
            _cursor.SetPosition(anchor);

        if (_settings.CenterOnDeactivate)
            CenterControls();
        OnStateChanged();
    }

    public void Toggle()
    {
        if (YokeActive)
            Deactivate();
        else
            Activate();
    }

    /// <summary>Called when the rudder button goes down or up.</summary>
    public void SetRudderHeld(bool held)
    {
        if (!_settings.Rudder.Enabled)
            return;

        if (held)
        {
            if (!YokeActive || _rudder.Holding)
                return;
            if (Relative)
                _rudderTravel = _rudder.Begin(new CursorPoint(0, 0))?.X ?? 0;
            else if (_rudder.Begin(_cursor.GetPosition()) is { } warp)
                _cursor.SetPosition(warp);
        }
        else
        {
            if (!_rudder.Holding)
                return;
            EndRudder();
        }
        OnStateChanged();
    }

    /// <summary>
    /// Relative mode: the mouse moved by this many pixels. Moves the yoke,
    /// or the rudder while the rudder button is held.
    /// </summary>
    public void OnMouseMove(int dx, int dy)
    {
        if (!CapturesMovement)
            return;

        if (_rudder.Holding)
        {
            // The yoke stays put while steering the rudder, as in absolute mode.
            int distance = _settings.Rudder.DeflectionDistance;
            _rudderTravel = Math.Clamp(_rudderTravel + dx, -distance, distance);
            _rudder.Update(new CursorPoint(_rudderTravel, 0));
            return;
        }

        double travel = _settings.Yoke.MouseTravel;
        _stick = new StickPosition(
            Math.Clamp(_stick.X + dx / travel, -1.0, 1.0),
            Math.Clamp(_stick.Y + dy / travel, -1.0, 1.0));
    }

    /// <summary>True when wheel movement should go to the throttle.</summary>
    public bool WantsWheel => _settings.Throttle.Enabled && (YokeActive || !_settings.Throttle.OnlyWhileYokeActive);

    /// <summary>Handles a wheel movement. Returns true if it was used for the throttle.</summary>
    public bool OnWheel(int delta)
    {
        if (!WantsWheel)
            return false;

        _lastWheelAt = _clock;
        if (_throttle.OnWheel(delta))
            Send(SimAxis.Throttle, AxisMath.ToThrottle(_throttle.Position));
        return true;
    }

    /// <summary>Puts the yoke and rudder back to neutral.</summary>
    public void CenterControls()
    {
        _yoke = YokeDeflection.Neutral;
        _stick = StickPosition.Center;
        _rudderTravel = 0;
        _rudder.Reset();
        Send(SimAxis.Ailerons, 0);
        Send(SimAxis.Elevator, 0);
        if (_settings.Rudder.Enabled)
            Send(SimAxis.Rudder, 0);

        // Otherwise the next tick would read the cursor and undo this.
        if (YokeActive && !Relative)
            _cursor.SetPosition(YokeMapper.ToCursor(_yoke, _area, _settings.Yoke));
        OnStateChanged();
    }

    /// <summary>Runs one of the <see cref="AppActions"/>. Returns false for unknown names.</summary>
    public bool RunAppAction(string action)
    {
        if (action.Equals(AppActions.ToggleYoke, StringComparison.OrdinalIgnoreCase))
        {
            Toggle();
            return true;
        }
        if (action.Equals(AppActions.CenterControls, StringComparison.OrdinalIgnoreCase))
        {
            CenterControls();
            return true;
        }
        return false;
    }

    /// <summary>Reads the cursor or mouse movement and sends any control that changed.</summary>
    public void Tick(double seconds)
    {
        _clock += seconds;
        double rudderBefore = _rudder.Deflection;

        if (YokeActive)
        {
            if (_rudder.Holding)
            {
                // In relative mode the rudder follows OnMouseMove.
                if (!Relative)
                    _rudder.Update(_cursor.GetPosition());
            }
            else
            {
                _yoke = Relative
                    ? YokeMapper.FromStick(_stick, _settings.Yoke)
                    : YokeMapper.FromCursor(_cursor.GetPosition(), _area, _settings.Yoke);
                Send(SimAxis.Ailerons, AxisMath.ToAxis(_yoke.Roll));
                Send(SimAxis.Elevator, AxisMath.ToAxis(_yoke.Pitch));
                _rudder.Tick(seconds);
            }
        }
        else
        {
            _rudder.Tick(seconds);
        }

        // Leave the rudder alone unless this app is steering it, so pedals
        // or a twist stick still work.
        if (_settings.Rudder.Enabled && (YokeActive || _rudder.Deflection != rudderBefore))
            Send(SimAxis.Rudder, AxisMath.ToAxis(Rudder));
    }

    public void ApplySettings(AppSettings settings)
    {
        // Switching between relative and absolute while flying would leave
        // the cursor parked or jump the yoke, so switch off first.
        if (YokeActive && settings.MouseMode != _settings.MouseMode)
            Deactivate();

        _settings = settings;
        _rudder.UpdateSettings(settings.Rudder);
        _throttle.UpdateSettings(settings.Throttle);
        if (!settings.Rudder.Enabled && _rudder.Holding)
            EndRudder();
        _lastSent.Clear();
    }

    public void Dispose()
    {
        _sim.ThrottleReported -= OnSimThrottle;
        _sim.StatusChanged -= OnSimStatusChanged;
    }

    private void EndRudder()
    {
        var anchor = _rudder.End();
        if (!Relative)
            _cursor.SetPosition(anchor);
    }

    private void Send(SimAxis axis, int value)
    {
        if (!_sim.IsConnected)
        {
            _lastSent.Clear();
            return;
        }
        if (_lastSent.TryGetValue(axis, out int last) && last == value)
            return;
        _lastSent[axis] = value;
        _sim.SetAxis(axis, value);
    }

    private void OnSimThrottle(object? sender, double position)
    {
        if (_clock - _lastWheelAt < ThrottleSyncHoldoffSeconds)
            return;
        _throttle.Sync(position);
    }

    private void OnSimStatusChanged(object? sender, EventArgs e)
    {
        // Resend everything after a reconnect.
        _lastSent.Clear();
    }

    private void OnStateChanged() => StateChanged?.Invoke(this, EventArgs.Empty);
}
