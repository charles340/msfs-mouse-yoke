using System.Diagnostics;
using System.Runtime.InteropServices;
using MsfsMouseYoke.Core.Control;
using MsfsMouseYoke.Core.Sim;
using static MsfsMouseYoke.Sim.SimConnectNative;

namespace MsfsMouseYoke.Sim;

/// <summary>
/// Talks to MSFS 2020 or 2024 through SimConnect. Works by polling: call
/// <see cref="Poll"/> from the UI timer and it drains incoming messages,
/// or tries to connect every few seconds while the simulator is not running.
/// </summary>
internal sealed class SimConnectLink : ISimLink
{
    private const string ClientName = "MSFS Mouse Yoke";
    private const double RetrySeconds = 3.0;
    private const int MaxMessagesPerPoll = 64;
    private const uint ThrottleDefinition = 1;
    private const uint ThrottleRequest = 1;

    private readonly Dictionary<string, uint> _eventIds = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<uint, string> _mapPackets = new();
    private readonly Stopwatch _sinceAttempt = new();
    private IntPtr _handle;
    private bool _opened;
    private uint _nextEventId = 1;
    private string _status = "Waiting for the simulator";

    public bool IsConnected => _handle != IntPtr.Zero && _opened;

    public string StatusText => _status;

    public event EventHandler? StatusChanged;
    public event EventHandler<double>? ThrottleReported;
    public event EventHandler<string>? Message;

    public void Poll()
    {
        if (_handle == IntPtr.Zero)
            TryConnect();
        else
            Drain();
    }

    public void SetAxis(SimAxis axis, int value) => SendEvent(AxisEvent(axis), AxisMath.ToEventData(value));

    public void SendEvent(string eventName, uint data = 0)
    {
        if (!IsConnected)
            return;

        if (!_eventIds.TryGetValue(eventName, out uint id))
        {
            id = _nextEventId++;
            if (Failed(SimConnect_MapClientEventToSimEvent(_handle, id, eventName), "map event " + eventName))
                return;
            // Keep the packet id so a NAME_UNRECOGNIZED reply can name the event.
            if (SimConnect_GetLastSentPacketID(_handle, out uint packet) >= 0)
            {
                if (_mapPackets.Count > 256)
                    _mapPackets.Clear();
                _mapPackets[packet] = eventName;
            }
            _eventIds[eventName] = id;
        }

        int hr = SimConnect_TransmitClientEvent(
            _handle, ObjectIdUser, id, data, GroupPriorityHighest, EventFlagGroupIdIsPriority);
        Failed(hr, "send " + eventName);
    }

    public void Dispose()
    {
        if (_handle != IntPtr.Zero)
            Close();
    }

    private static string AxisEvent(SimAxis axis) => axis switch
    {
        SimAxis.Ailerons => "AXIS_AILERONS_SET",
        SimAxis.Elevator => "AXIS_ELEVATOR_SET",
        SimAxis.Rudder => "AXIS_RUDDER_SET",
        // THROTTLE_SET takes 0 (idle) to 16383 (full) and moves every engine's lever.
        SimAxis.Throttle => "THROTTLE_SET",
        _ => throw new ArgumentOutOfRangeException(nameof(axis)),
    };

    private void TryConnect()
    {
        if (_sinceAttempt.IsRunning && _sinceAttempt.Elapsed.TotalSeconds < RetrySeconds)
            return;
        _sinceAttempt.Restart();

        try
        {
            int hr = SimConnect_Open(out IntPtr handle, ClientName, IntPtr.Zero, 0, IntPtr.Zero, 0);
            if (hr < 0 || handle == IntPtr.Zero)
            {
                // The usual result when the simulator is not running.
                SetStatus("Waiting for the simulator");
                return;
            }

            _handle = handle;
            _opened = false;
            _eventIds.Clear();
            _mapPackets.Clear();
            _nextEventId = 1;
            RequestThrottle();
            SetStatus("Connecting");
            Drain();
        }
        catch (DllNotFoundException)
        {
            SetStatus("SimConnect.dll not found");
        }
        catch (BadImageFormatException)
        {
            SetStatus("SimConnect.dll is not a 64-bit library");
        }
        catch (EntryPointNotFoundException)
        {
            SetStatus("SimConnect.dll is missing functions this app needs");
        }
    }

    private void RequestThrottle()
    {
        SimConnect_AddToDataDefinition(
            _handle, ThrottleDefinition, "GENERAL ENG THROTTLE LEVER POSITION:1", "percent",
            DataTypeFloat64, 0f, Unused);
        SimConnect_RequestDataOnSimObject(
            _handle, ThrottleRequest, ThrottleDefinition, ObjectIdUser, PeriodSecond, 0, 0, 0, 0);
    }

    private void Drain()
    {
        for (int i = 0; i < MaxMessagesPerPoll && _handle != IntPtr.Zero; i++)
        {
            // E_FAIL here just means the queue is empty.
            if (SimConnect_GetNextDispatch(_handle, out IntPtr data, out uint size) < 0 || data == IntPtr.Zero)
                return;
            if (size >= RecvHeaderSize)
                Handle(data, size);
        }
    }

    private void Handle(IntPtr data, uint size)
    {
        var id = (RecvId)(uint)Marshal.ReadInt32(data, 8);
        switch (id)
        {
            case RecvId.Open:
                _opened = true;
                string name = Marshal.PtrToStringAnsi(data + RecvHeaderSize) ?? "";
                int major = Marshal.ReadInt32(data, OpenVersionMajorOffset);
                int minor = Marshal.ReadInt32(data, OpenVersionMajorOffset + 4);
                Message?.Invoke(this, $"SimConnect open: {name} {major}.{minor}");
                SetStatus("Connected to " + DescribeSim(name, major));
                break;

            case RecvId.Quit:
                Message?.Invoke(this, "Simulator closed");
                Close();
                SetStatus("Waiting for the simulator");
                break;

            case RecvId.Exception:
                uint code = (uint)Marshal.ReadInt32(data, RecvHeaderSize);
                uint sendId = (uint)Marshal.ReadInt32(data, RecvHeaderSize + 4);
                if (code == SimConnectExceptions.NameUnrecognized && _mapPackets.TryGetValue(sendId, out string? eventName))
                    Message?.Invoke(this, $"The simulator does not know the event \"{eventName}\"");
                else
                    Message?.Invoke(this, $"SimConnect error {SimConnectExceptions.GetName(code)} (packet {sendId})");
                break;

            case RecvId.SimObjectData:
                uint request = (uint)Marshal.ReadInt32(data, RecvHeaderSize);
                if (request == ThrottleRequest && size >= SimObjectDataOffset + sizeof(double))
                {
                    double percent = BitConverter.Int64BitsToDouble(Marshal.ReadInt64(data, SimObjectDataOffset));
                    ThrottleReported?.Invoke(this, Math.Clamp(percent / 100.0, 0.0, 1.0));
                }
                break;
        }
    }

    /// <summary>MSFS 2020 reports itself as version 11, MSFS 2024 as 12.</summary>
    private static string DescribeSim(string name, int major) => major switch
    {
        11 => "MSFS 2020",
        12 => "MSFS 2024",
        _ => string.IsNullOrEmpty(name) ? "the simulator" : name,
    };

    private bool Failed(int hr, string what)
    {
        if (hr >= 0)
            return false;
        Message?.Invoke(this, $"SimConnect could not {what} (0x{hr:X8}), reconnecting");
        Close();
        SetStatus("Lost the connection, retrying");
        return true;
    }

    private void Close()
    {
        try
        {
            SimConnect_Close(_handle);
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException)
        {
        }
        _handle = IntPtr.Zero;
        _opened = false;
        _sinceAttempt.Restart();
    }

    private void SetStatus(string status)
    {
        if (status == _status)
            return;
        _status = status;
        StatusChanged?.Invoke(this, EventArgs.Empty);
    }
}
