namespace MsfsMouseYoke.Core.Settings;

public sealed class ThrottleSettings
{
    /// <summary>Use the scroll wheel to move the throttle levers.</summary>
    public bool Enabled { get; set; }

    /// <summary>Throttle change per wheel notch, in percent.</summary>
    public double StepPercent { get; set; } = 5.0;

    /// <summary>By default scrolling away from you adds throttle. This flips it.</summary>
    public bool InvertWheel { get; set; }

    /// <summary>
    /// Only take over the wheel while mouse yoke is on, so it still works for
    /// cockpit knobs and zoom the rest of the time.
    /// </summary>
    public bool OnlyWhileYokeActive { get; set; } = true;

    public void Normalize()
    {
        StepPercent = YokeSettings.Clamp(StepPercent, 0.5, 25.0, 5.0);
    }
}
