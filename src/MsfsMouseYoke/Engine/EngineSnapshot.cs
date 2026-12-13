using MsfsMouseYoke.Core.Control;

namespace MsfsMouseYoke.Engine;

/// <summary>What the engine thread is doing, published after every update for the UI to read.</summary>
internal sealed record EngineSnapshot
{
    public static EngineSnapshot Starting { get; } = new();

    public bool Connected { get; init; }

    public string SimStatus { get; init; } = "Starting";

    public bool TestMode { get; init; }

    public bool YokeActive { get; init; }

    public bool RudderHeld { get; init; }

    public double Roll { get; init; }

    /// <summary>+1 is pulled all the way back.</summary>
    public double Pitch { get; init; }

    public double Rudder { get; init; }

    public double Throttle { get; init; }

    /// <summary>The area mouse yoke was switched on over, in physical pixels.</summary>
    public ScreenRect Area { get; init; }

    public bool SimFullscreen { get; init; }
}
