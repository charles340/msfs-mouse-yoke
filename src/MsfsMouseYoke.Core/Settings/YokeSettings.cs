namespace MsfsMouseYoke.Core.Settings;

public sealed class YokeSettings
{
    /// <summary>
    /// Relative mode: pixels of mouse movement from center to full
    /// deflection, 100 to 3000.
    /// </summary>
    public int MouseTravel { get; set; } = 600;

    /// <summary>
    /// Absolute mode: share of the area (0.2 to 1.0) that maps to full travel. At 1.0 the
    /// screen edges are full deflection, the same as the X-Plane plugin.
    /// Smaller values reach full deflection before the edge.
    /// </summary>
    public double UsableArea { get; set; } = 1.0;

    /// <summary>Dead band around the center, 0 to 0.5.</summary>
    public double Deadzone { get; set; }

    /// <summary>Response curve exponent, 1.0 (linear) to 3.0.</summary>
    public double Curve { get; set; } = 1.0;

    public bool InvertPitch { get; set; }
    public bool InvertRoll { get; set; }

    public void Normalize()
    {
        MouseTravel = Math.Clamp(MouseTravel, 100, 3000);
        UsableArea = Clamp(UsableArea, 0.2, 1.0, 1.0);
        Deadzone = Clamp(Deadzone, 0.0, 0.5, 0.0);
        Curve = Clamp(Curve, 1.0, 3.0, 1.0);
    }

    internal static double Clamp(double value, double min, double max, double fallback) =>
        double.IsFinite(value) ? Math.Clamp(value, min, max) : fallback;
}
