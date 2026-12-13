using MsfsMouseYoke.Core.Settings;
using MsfsMouseYoke.Core.Sim;

namespace MsfsMouseYoke.Core.Control;

/// <summary>
/// Turns cursor position, rudder button and scroll wheel into control
/// inputs and sends them to the simulator. <see cref="Tick"/> plays the
/// part of the flight loop callback in BetterMouseYoke.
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

    public YokeDeflection Yoke => _yoke;

    /// <summary>Rudder as sent to the simulator, -1 (left) to 1 (right).</summary>
    public double Rudder => _settings.Rudder.Invert ? -_rudder.Deflection : _rudder.Deflection;

    public double Throttle => _throttle.Position;

    /// <summary>The screen area the cursor maps onto, captured when mouse yoke was switched on.</summary>
    public ScreenRect ActiveArea => _area;

    public CursorPoint RudderAnchor => _rudder.Anchor;

    public AppSettings Settings => _settings;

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

        // BetterMouseYoke reads the yoke position back from the sim here.
        // The last position sent from this app works just as well and does
        // not depend on how each aircraft reports its yoke.
        if (_settings.AlignCursorOnActivate)
            _cursor.SetPosition(YokeMapper.ToCursor(_yoke, _area, _settings.Yoke));

        YokeActive = true;
        OnStateChanged();
        return true;
    }

    public void Deactivate()
    {
        if (!YokeActive)
            return;

        if (_rudder.Holding)
            _cursor.SetPosition(_rudder.End());

        YokeActive = false;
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
            if (_rudder.Begin(_cursor.GetPosition()) is { } warp)
                _cursor.SetPosition(warp);
        }
        else
        {
            if (!_rudder.Holding)
                return;
            _cursor.SetPosition(_rudder.End());
        }
        OnStateChanged();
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
        _rudder.Reset();
        Send(SimAxis.Ailerons, 0);
        Send(SimAxis.Elevator, 0);
        if (_settings.Rudder.Enabled)
            Send(SimAxis.Rudder, 0);

        // Otherwise the next tick would read the cursor and undo this.
        if (YokeActive)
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

    /// <summary>Reads the cursor and sends any control that changed.</summary>
    public void Tick(double seconds)
    {
        _clock += seconds;
        double rudderBefore = _rudder.Deflection;

        if (YokeActive)
        {
            var cursor = _cursor.GetPosition();
            if (_rudder.Holding)
            {
                _rudder.Update(cursor);
            }
            else
            {
                _yoke = YokeMapper.FromCursor(cursor, _area, _settings.Yoke);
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
        _settings = settings;
        _rudder.UpdateSettings(settings.Rudder);
        _throttle.UpdateSettings(settings.Throttle);
        if (!settings.Rudder.Enabled && _rudder.Holding)
            _cursor.SetPosition(_rudder.End());
        _lastSent.Clear();
    }

    public void Dispose()
    {
        _sim.ThrottleReported -= OnSimThrottle;
        _sim.StatusChanged -= OnSimStatusChanged;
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
