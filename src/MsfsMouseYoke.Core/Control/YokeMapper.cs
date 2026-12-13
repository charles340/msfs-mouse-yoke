using MsfsMouseYoke.Core.Settings;

namespace MsfsMouseYoke.Core.Control;

/// <summary>
/// Yoke position. Roll is +1 at full right. Pitch is +1 with the yoke
/// pulled all the way back (nose up).
/// </summary>
public readonly record struct YokeDeflection(double Roll, double Pitch)
{
    public static YokeDeflection Neutral => default;
}

/// <summary>
/// Where the mouse has put the stick, -1 to 1 on each axis, before the
/// dead zone, curve and invert settings. X is +1 at full right, Y is +1
/// pulled all the way back.
/// </summary>
public readonly record struct StickPosition(double X, double Y)
{
    public static StickPosition Center => default;
}

/// <summary>
/// Turns mouse input into yoke deflection. The absolute mapping is taken
/// from BetterMouseYoke: the center of the area is neutral, the left and
/// right edges are full roll, the top edge is full forward and the bottom
/// edge is full back.
/// </summary>
public static class YokeMapper
{
    public static YokeDeflection FromCursor(CursorPoint cursor, ScreenRect area, YokeSettings settings)
    {
        if (area.IsEmpty)
            return YokeDeflection.Neutral;

        return FromStick(new StickPosition(
            (cursor.X - area.CenterX) / HalfWidth(area, settings),
            (cursor.Y - area.CenterY) / HalfHeight(area, settings)), settings);
    }

    /// <summary>Applies the dead zone, curve and invert settings.</summary>
    public static YokeDeflection FromStick(StickPosition stick, YokeSettings settings)
    {
        double roll = Shape(stick.X, settings);
        double pitch = Shape(stick.Y, settings);

        return new YokeDeflection(
            settings.InvertRoll ? -roll : roll,
            settings.InvertPitch ? -pitch : pitch);
    }

    /// <summary>The stick position that <see cref="FromStick"/> turns into <paramref name="deflection"/>.</summary>
    public static StickPosition ToStick(YokeDeflection deflection, YokeSettings settings) => new(
        Unshape(settings.InvertRoll ? -deflection.Roll : deflection.Roll, settings),
        Unshape(settings.InvertPitch ? -deflection.Pitch : deflection.Pitch, settings));

    /// <summary>
    /// Where the cursor has to be for <see cref="FromCursor"/> to return
    /// <paramref name="deflection"/>. Used to put the cursor back where the
    /// yoke is when mouse control is switched on again.
    /// </summary>
    public static CursorPoint ToCursor(YokeDeflection deflection, ScreenRect area, YokeSettings settings)
    {
        if (area.IsEmpty)
            return new CursorPoint(area.Left, area.Top);

        var stick = ToStick(deflection, settings);
        int x = (int)Math.Round(area.CenterX + stick.X * HalfWidth(area, settings));
        int y = (int)Math.Round(area.CenterY + stick.Y * HalfHeight(area, settings));
        return new CursorPoint(
            Math.Clamp(x, area.Left, area.Right - 1),
            Math.Clamp(y, area.Top, area.Bottom - 1));
    }

    private static double HalfWidth(ScreenRect area, YokeSettings s) => area.Width * s.UsableArea / 2.0;

    private static double HalfHeight(ScreenRect area, YokeSettings s) => area.Height * s.UsableArea / 2.0;

    private static double Shape(double value, YokeSettings s)
    {
        value = Math.Clamp(value, -1.0, 1.0);
        value = AxisMath.ApplyDeadzone(value, s.Deadzone);
        return AxisMath.ApplyCurve(value, s.Curve);
    }

    private static double Unshape(double value, YokeSettings s)
    {
        value = Math.Clamp(value, -1.0, 1.0);
        value = AxisMath.RemoveCurve(value, s.Curve);
        return AxisMath.RemoveDeadzone(value, s.Deadzone);
    }
}
