namespace MsfsMouseYoke.Core.Sim;

/// <summary>
/// A pretend simulator that is always connected and keeps whatever it is
/// sent. Lets the app be tried out on a machine without MSFS, and is used
/// by the unit tests.
/// </summary>
public sealed class TestModeLink : ISimLink
{
    private const int MaxRecordedEvents = 100;

    private readonly Dictionary<SimAxis, int> _axes = new();
    private readonly List<(string Name, uint Data)> _events = new();

    public bool IsConnected { get; private set; } = true;

    public string StatusText => IsConnected ? "Test mode (no simulator)" : "Test mode (disconnected)";

    public event EventHandler? StatusChanged;
    public event EventHandler<double>? ThrottleReported;
    public event EventHandler<string>? Message;

    /// <summary>Number of SetAxis calls, to check that unchanged values are not resent.</summary>
    public int AxisWrites { get; private set; }

    public IReadOnlyList<(string Name, uint Data)> SentEvents => _events;

    public int? GetAxis(SimAxis axis) => _axes.TryGetValue(axis, out int value) ? value : null;

    public void SetAxis(SimAxis axis, int value)
    {
        if (!IsConnected)
            return;
        _axes[axis] = value;
        AxisWrites++;
    }

    public void SendEvent(string eventName, uint data = 0)
    {
        if (!IsConnected)
            return;
        if (_events.Count == MaxRecordedEvents)
            _events.RemoveAt(0);
        _events.Add((eventName, data));
        Message?.Invoke(this, data == 0 ? $"Event {eventName}" : $"Event {eventName} ({data})");
    }

    public void Poll()
    {
    }

    /// <summary>Pretends the simulator reported a throttle lever position.</summary>
    public void ReportThrottle(double position) => ThrottleReported?.Invoke(this, position);

    public void SetConnected(bool connected)
    {
        if (IsConnected == connected)
            return;
        IsConnected = connected;
        StatusChanged?.Invoke(this, EventArgs.Empty);
    }

    public void Dispose()
    {
    }
}
