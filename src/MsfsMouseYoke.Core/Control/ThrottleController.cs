using MsfsMouseYoke.Core.Settings;

namespace MsfsMouseYoke.Core.Control;

/// <summary>Turns scroll wheel movement into a throttle lever position.</summary>
public sealed class ThrottleController
{
    /// <summary>Wheel delta Windows reports for one notch.</summary>
    public const int WheelNotch = 120;

    private ThrottleSettings _settings;

    public ThrottleController(ThrottleSettings settings)
    {
        _settings = settings;
    }

    /// <summary>Lever position, 0 (idle) to 1 (full).</summary>
    public double Position { get; private set; }

    public void UpdateSettings(ThrottleSettings settings) => _settings = settings;

    /// <summary>
    /// Applies a wheel movement. Mice with smooth scrolling report deltas
    /// smaller than one notch; those move the lever by a matching fraction
    /// of a step. Returns true if the position changed.
    /// </summary>
    public bool OnWheel(int delta)
    {
        double notches = delta / (double)WheelNotch;
        if (_settings.InvertWheel)
            notches = -notches;

        double next = Math.Clamp(Position + notches * _settings.StepPercent / 100.0, 0.0, 1.0);
        if (next == Position)
            return false;

        Position = next;
        return true;
    }

    /// <summary>Takes over the lever position reported by the simulator.</summary>
    public void Sync(double position)
    {
        if (double.IsFinite(position))
            Position = Math.Clamp(position, 0.0, 1.0);
    }
}
