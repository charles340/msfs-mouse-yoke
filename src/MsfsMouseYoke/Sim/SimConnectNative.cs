using System.Runtime.InteropServices;

namespace MsfsMouseYoke.Sim;

/// <summary>
/// The parts of the native SimConnect C API this app uses. Signatures follow
/// SimConnect.h from the MSFS SDK. On x64 there is only one calling
/// convention, so the defaults are right.
/// </summary>
internal static class SimConnectNative
{
    private const string Dll = SimConnectLibrary.FileName;

    public const uint ObjectIdUser = 0;
    public const uint Unused = uint.MaxValue;
    public const uint GroupPriorityHighest = 1;
    public const uint EventFlagGroupIdIsPriority = 0x10;
    public const uint DataTypeFloat64 = 4;
    public const uint PeriodSecond = 4;

    /// <summary>Size of SIMCONNECT_RECV: dwSize, dwVersion, dwID.</summary>
    public const int RecvHeaderSize = 12;

    /// <summary>Offset of dwData in SIMCONNECT_RECV_SIMOBJECT_DATA.</summary>
    public const int SimObjectDataOffset = RecvHeaderSize + 7 * 4;

    /// <summary>Offset of dwApplicationVersionMajor in SIMCONNECT_RECV_OPEN, after the 256 byte name.</summary>
    public const int OpenVersionMajorOffset = RecvHeaderSize + 256;

    [DllImport(Dll, ExactSpelling = true, CharSet = CharSet.Ansi, BestFitMapping = false)]
    public static extern int SimConnect_Open(
        out IntPtr handle, string name, IntPtr hWnd, uint userEventWin32, IntPtr eventHandle, uint configIndex);

    [DllImport(Dll, ExactSpelling = true)]
    public static extern int SimConnect_Close(IntPtr handle);

    [DllImport(Dll, ExactSpelling = true, CharSet = CharSet.Ansi, BestFitMapping = false)]
    public static extern int SimConnect_MapClientEventToSimEvent(IntPtr handle, uint eventId, string eventName);

    [DllImport(Dll, ExactSpelling = true)]
    public static extern int SimConnect_TransmitClientEvent(
        IntPtr handle, uint objectId, uint eventId, uint data, uint groupId, uint flags);

    [DllImport(Dll, ExactSpelling = true, CharSet = CharSet.Ansi, BestFitMapping = false)]
    public static extern int SimConnect_AddToDataDefinition(
        IntPtr handle, uint defineId, string datumName, string? unitsName, uint datumType, float epsilon, uint datumId);

    [DllImport(Dll, ExactSpelling = true)]
    public static extern int SimConnect_RequestDataOnSimObject(
        IntPtr handle, uint requestId, uint defineId, uint objectId, uint period,
        uint flags, uint origin, uint interval, uint limit);

    [DllImport(Dll, ExactSpelling = true)]
    public static extern int SimConnect_GetNextDispatch(IntPtr handle, out IntPtr data, out uint size);

    [DllImport(Dll, ExactSpelling = true)]
    public static extern int SimConnect_GetLastSentPacketID(IntPtr handle, out uint sendId);
}

/// <summary>SIMCONNECT_RECV_ID values this app handles.</summary>
internal enum RecvId : uint
{
    Null = 0,
    Exception = 1,
    Open = 2,
    Quit = 3,
    Event = 4,
    SimObjectData = 8,
}

/// <summary>Names for the SIMCONNECT_EXCEPTION codes that come up in practice.</summary>
internal static class SimConnectExceptions
{
    private static readonly string[] Names =
    [
        "NONE", "ERROR", "SIZE_MISMATCH", "UNRECOGNIZED_ID", "UNOPENED", "VERSION_MISMATCH",
        "TOO_MANY_GROUPS", "NAME_UNRECOGNIZED", "TOO_MANY_EVENT_NAMES", "EVENT_ID_DUPLICATE",
        "TOO_MANY_MAPS", "TOO_MANY_OBJECTS", "TOO_MANY_REQUESTS",
    ];

    public const uint NameUnrecognized = 7;

    public static string GetName(uint code) => code < Names.Length ? Names[code] : "code " + code;
}
