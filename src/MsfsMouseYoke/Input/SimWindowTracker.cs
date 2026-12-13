using System.Diagnostics;
using MsfsMouseYoke.Core.Control;
using static MsfsMouseYoke.Native.User32;

namespace MsfsMouseYoke.Input;

/// <summary>Tells whether an MSFS window is in the foreground and where it is.</summary>
internal sealed class SimWindowTracker
{
    /// <summary>
    /// Process names without ".exe". The Steam and Microsoft Store builds
    /// of each version use the same name.
    /// </summary>
    private static readonly string[] SimProcessNames = ["FlightSimulator", "FlightSimulator2024"];

    private IntPtr _lastWindow;
    private bool _lastIsSim;

    /// <summary>Called on every mouse button and key event, so it caches the last answer per window.</summary>
    public bool IsSimFocused() => SimWindow() != IntPtr.Zero;

    /// <summary>
    /// The client area of the focused simulator window in screen pixels,
    /// or null if the simulator is not in front.
    /// </summary>
    public ScreenRect? GetSimArea()
    {
        IntPtr window = SimWindow();
        if (window == IntPtr.Zero || !GetClientRect(window, out RECT rect))
            return null;

        var origin = new POINT();
        if (!ClientToScreen(window, ref origin))
            return null;

        var area = new ScreenRect(origin.X, origin.Y, rect.Right - rect.Left, rect.Bottom - rect.Top);
        return area.IsEmpty ? null : area;
    }

    /// <summary>
    /// True when the focused simulator window covers its whole monitor, as
    /// it does in full screen. A topmost window drawn over a full screen
    /// game can make Windows take the game out of its fast full screen
    /// path or minimize it, so the indicator stays hidden then.
    /// </summary>
    public bool IsSimFullscreen()
    {
        IntPtr window = SimWindow();
        if (window == IntPtr.Zero || !GetWindowRect(window, out RECT rect))
            return false;

        IntPtr monitor = MonitorFromWindow(window, MONITOR_DEFAULTTONEAREST);
        var info = new MONITORINFO { cbSize = System.Runtime.InteropServices.Marshal.SizeOf<MONITORINFO>() };
        if (!GetMonitorInfoW(monitor, ref info))
            return false;

        var m = info.rcMonitor;
        return rect.Left <= m.Left && rect.Top <= m.Top && rect.Right >= m.Right && rect.Bottom >= m.Bottom;
    }

    private IntPtr SimWindow()
    {
        IntPtr window = GetForegroundWindow();
        if (window == IntPtr.Zero)
            return IntPtr.Zero;

        if (window != _lastWindow)
        {
            _lastWindow = window;
            _lastIsSim = BelongsToSim(window);
        }
        return _lastIsSim ? window : IntPtr.Zero;
    }

    private static bool BelongsToSim(IntPtr window)
    {
        GetWindowThreadProcessId(window, out uint pid);
        if (pid == 0)
            return false;

        try
        {
            using var process = Process.GetProcessById((int)pid);
            return SimProcessNames.Contains(process.ProcessName, StringComparer.OrdinalIgnoreCase);
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            // The process exited, or we are not allowed to look at it.
            return false;
        }
    }
}
