using MsfsMouseYoke.Core.Settings;

namespace MsfsMouseYoke.Core.Control;

/// <summary>
/// Rudder mode from BetterMouseYoke. While the rudder button is held, the
/// sideways distance from the point where it went down sets the rudder.
/// When it is released, the cursor goes back to that point so the yoke
/// does not jump, and the rudder eases back to center.
/// </summary>
public sealed class RudderController
{
    private RudderSettings _settings;
    private CursorPoint _anchor;

    public RudderController(RudderSettings settings)
    {
        _settings = settings;
    }

    /// <summary>Current rudder, -1 (full left) to 1 (full right), before inversion.</summary>
    public double Deflection { get; private set; }

    public bool Holding { get; private set; }

    /// <summary>Where the cursor was when the rudder button went down.</summary>
    public CursorPoint Anchor => _anchor;

    public bool IsCentered => Deflection == 0;

    public void UpdateSettings(RudderSettings settings) => _settings = settings;

    /// <summary>
    /// Starts rudder mode. Returns the point the cursor should be moved to,
    /// or null if it can stay where it is.
    /// </summary>
    public CursorPoint? Begin(CursorPoint cursor)
    {
        if (Holding)
            return null;

        Holding = true;
        _anchor = cursor;

        if (!_settings.AlignCursor || Deflection == 0)
            return null;

        int offset = (int)Math.Round(Deflection * _settings.DeflectionDistance);
        return cursor with { X = cursor.X + offset };
    }

    public void Update(CursorPoint cursor)
    {
        if (!Holding)
            return;

        int distance = _settings.DeflectionDistance;
        int dx = Math.Clamp(cursor.X - _anchor.X, -distance, distance);
        Deflection = dx / (double)distance;
    }

    /// <summary>Ends rudder mode and returns the point the cursor should go back to.</summary>
    public CursorPoint End()
    {
        Holding = false;
        return _anchor;
    }

    /// <summary>Moves the rudder toward center while the button is up.</summary>
    public void Tick(double seconds)
    {
        if (Holding || !_settings.ReturnToCenter || Deflection == 0)
            return;
        Deflection = AxisMath.MoveToward(Deflection, 0, seconds * _settings.ReturnSpeed);
    }

    public void Reset()
    {
        Holding = false;
        Deflection = 0;
    }
}
