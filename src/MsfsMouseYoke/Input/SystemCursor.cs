using MsfsMouseYoke.Core.Control;
using MsfsMouseYoke.Native;

namespace MsfsMouseYoke.Input;

/// <summary>The real mouse cursor, in physical pixels (the app is per-monitor DPI aware).</summary>
internal sealed class SystemCursor : ICursor
{
    public CursorPoint GetPosition() =>
        User32.GetCursorPos(out var p) ? new CursorPoint(p.X, p.Y) : default;

    public void SetPosition(CursorPoint point) => User32.SetCursorPos(point.X, point.Y);
}
