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
/// Absolute mapping from cursor to yoke, taken from BetterMouseYoke: the
/// center of the area is neutral, the left and right edges are full roll,
/// the top edge is full forward and the bottom edge is full back.
/// </summary>
public static class YokeMapper
{
    public static YokeDeflection FromCursor(CursorPoint cursor, ScreenRect area, YokeSettings settings)
    {
        if (area.IsEmpty)
            return YokeDeflection.Neutral;

        double roll = Shape((cursor.X - area.CenterX) / HalfWidth(area, settings), settings);
        double pitch = Shape((cursor.Y - area.CenterY) / HalfHeight(area, settings), settings);

        return new YokeDeflection(
            settings.InvertRoll ? -roll : roll,
            settings.InvertPitch ? -pitch : pitch);
    }

    /// <summary>
    /// Where the cursor has to be for <see cref="FromCursor"/> to return
    /// <paramref name="deflection"/>. Used to put the cursor back where the
    /// yoke is when mouse control is switched on again.
    /// </summary>
    public static CursorPoint ToCursor(YokeDeflection deflection, ScreenRect area, YokeSettings settings)
    {
        if (area.IsEmpty)
            return new CursorPoint(area.Left, area.Top);

        double roll = Unshape(settings.InvertRoll ? -deflection.Roll : deflection.Roll, settings);
        double pitch = Unshape(settings.InvertPitch ? -deflection.Pitch : deflection.Pitch, settings);

        int x = (int)Math.Round(area.CenterX + roll * HalfWidth(area, settings));
        int y = (int)Math.Round(area.CenterY + pitch * HalfHeight(area, settings));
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
