namespace MsfsMouseYoke.Core.Sim;

public enum SimAxis
{
    Ailerons,
    Elevator,
    Rudder,
    Throttle,
}

/// <summary>
/// Connection to the simulator. The real one talks to MSFS through
/// SimConnect; <see cref="TestModeLink"/> stands in when no simulator is
/// available.
/// </summary>
public interface ISimLink : IDisposable
{
    bool IsConnected { get; }

    /// <summary>Short status for the main window, for example "Connected to MSFS 2024".</summary>
    string StatusText { get; }

    event EventHandler? StatusChanged;

    /// <summary>Raised with the throttle lever position (0 to 1) reported by the simulator.</summary>
    event EventHandler<double>? ThrottleReported;

    /// <summary>Raised with a line worth showing in the log.</summary>
    event EventHandler<string>? Message;

    /// <summary>
    /// Sets an axis. Ailerons, elevator and rudder take -16383 to 16383;
    /// throttle takes 0 to 16383.
    /// </summary>
    void SetAxis(SimAxis axis, int value);

    /// <summary>Sends a simulator event by name, for example "GEAR_TOGGLE".</summary>
    void SendEvent(string eventName, uint data = 0);

    /// <summary>Handles incoming messages and reconnects when needed. Call it often.</summary>
    void Poll();
}
