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
