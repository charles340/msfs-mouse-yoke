using MsfsMouseYoke.Core.Control;
using MsfsMouseYoke.Native;

namespace MsfsMouseYoke.Input;

/// <summary>The real mouse cursor, in physical pixels (the app is per-monitor DPI aware).</summary>
internal sealed class SystemCursor : ICursor
{
    /// <summary>
    /// Where this app last put the cursor. The mouse hook may see that move
    /// as injected input and must not count it as the user moving the mouse.
    /// </summary>
    public CursorPoint? LastSet { get; private set; }

    public CursorPoint GetPosition() =>
        User32.GetCursorPos(out var p) ? new CursorPoint(p.X, p.Y) : default;

    public void SetPosition(CursorPoint point)
    {
        LastSet = point;
        User32.SetCursorPos(point.X, point.Y);
    }

    /// <summary>The whole monitor the point is on, in physical pixels.</summary>
    public static ScreenRect MonitorAt(CursorPoint point)
    {
        IntPtr monitor = User32.MonitorFromPoint(new User32.POINT { X = point.X, Y = point.Y }, User32.MONITOR_DEFAULTTONEAREST);
        var info = new User32.MONITORINFO { cbSize = System.Runtime.InteropServices.Marshal.SizeOf<User32.MONITORINFO>() };
        if (!User32.GetMonitorInfoW(monitor, ref info))
            return default;
        var r = info.rcMonitor;
        return new ScreenRect(r.Left, r.Top, r.Right - r.Left, r.Bottom - r.Top);
    }
}
