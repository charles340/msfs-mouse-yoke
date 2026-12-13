namespace MsfsMouseYoke.Core.Control;

/// <summary>
/// Helpers for turning normalized control values (-1 to 1) into the
/// integer range the SimConnect axis events take.
/// </summary>
public static class AxisMath
{
    /// <summary>Largest magnitude the AXIS_*_SET and THROTTLE_SET events take.</summary>
    public const int AxisMax = 16383;

    /// <summary>
    /// Zeroes out values inside the dead band and rescales the rest so
    /// the output still reaches -1 and 1 at the ends.
    /// </summary>
    public static double ApplyDeadzone(double value, double deadzone)
    {
        if (deadzone <= 0)
            return value;
        if (deadzone >= 1)
            return 0;
        double magnitude = Math.Abs(value);
        if (magnitude <= deadzone)
            return 0;
        return Math.Sign(value) * (magnitude - deadzone) / (1 - deadzone);
    }

    /// <summary>Reverses <see cref="ApplyDeadzone"/> for values outside the dead band.</summary>
    public static double RemoveDeadzone(double value, double deadzone)
    {
        if (deadzone <= 0 || value == 0)
            return value;
        return Math.Sign(value) * (Math.Abs(value) * (1 - deadzone) + deadzone);
    }

    /// <summary>
    /// Applies a power curve. An exponent of 1 is linear; larger values
    /// make small movements near the center count for less.
    /// </summary>
    public static double ApplyCurve(double value, double exponent)
    {
        if (exponent <= 0)
            throw new ArgumentOutOfRangeException(nameof(exponent), "Exponent must be positive.");
        return Math.Sign(value) * Math.Pow(Math.Abs(value), exponent);
    }

    /// <summary>Reverses <see cref="ApplyCurve"/>.</summary>
    public static double RemoveCurve(double value, double exponent) => ApplyCurve(value, 1.0 / exponent);

    /// <summary>Converts -1..1 into -16383..16383.</summary>
    public static int ToAxis(double value) => (int)Math.Round(Math.Clamp(value, -1.0, 1.0) * AxisMax);

    /// <summary>Converts 0..1 into 0..16383 for THROTTLE_SET.</summary>
    public static int ToThrottle(double value) => (int)Math.Round(Math.Clamp(value, 0.0, 1.0) * AxisMax);

    /// <summary>
    /// SimConnect passes event data as a DWORD. Negative axis values are
    /// sent as their two's complement bit pattern.
    /// </summary>
    public static uint ToEventData(int value) => unchecked((uint)value);

    /// <summary>Moves <paramref name="current"/> toward <paramref name="target"/> by at most <paramref name="maxDelta"/>.</summary>
    public static double MoveToward(double current, double target, double maxDelta)
    {
        if (maxDelta <= 0)
            return current;
        double diff = target - current;
        if (Math.Abs(diff) <= maxDelta)
            return target;
        return current + Math.Sign(diff) * maxDelta;
    }
}
