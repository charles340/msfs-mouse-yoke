using MsfsMouseYoke.Core.Input;

namespace MsfsMouseYoke.Core.Settings;

public sealed class RudderSettings
{
    /// <summary>Hold <see cref="Button"/> while the yoke is on to steer the rudder instead.</summary>
    public bool Enabled { get; set; } = true;

    public MouseButton Button { get; set; } = MouseButton.Left;

    /// <summary>Pixels of sideways mouse travel from the hold point to full rudder.</summary>
    public int DeflectionDistance { get; set; } = 200;

    /// <summary>Ease the rudder back to center after the button is released.</summary>
    public bool ReturnToCenter { get; set; } = true;

    /// <summary>
    /// Units per second. The default of 2.0 takes half a second to go from
    /// full deflection back to center.
    /// </summary>
    public double ReturnSpeed { get; set; } = 2.0;

    /// <summary>
    /// When rudder mode starts while the rudder is still deflected, move the
    /// cursor sideways so the deflection carries on from where it is.
    /// </summary>
    public bool AlignCursor { get; set; } = true;

    public bool Invert { get; set; }

    public void Normalize()
    {
        DeflectionDistance = Math.Clamp(DeflectionDistance, 20, 2000);
        ReturnSpeed = YokeSettings.Clamp(ReturnSpeed, 0.1, 20.0, 2.0);
        if (Button == MouseButton.None)
            Button = MouseButton.Left;
    }
}
