namespace MsfsMouseYoke.Core.Control;

/// <summary>A point in screen pixels.</summary>
public readonly record struct CursorPoint(int X, int Y);

/// <summary>A rectangle in screen pixels, for example the simulator window or a monitor.</summary>
public readonly record struct ScreenRect(int Left, int Top, int Width, int Height)
{
    public int Right => Left + Width;
    public int Bottom => Top + Height;
    public double CenterX => Left + Width / 2.0;
    public double CenterY => Top + Height / 2.0;
    public bool IsEmpty => Width <= 0 || Height <= 0;

    public bool Contains(CursorPoint p) => p.X >= Left && p.X < Right && p.Y >= Top && p.Y < Bottom;
}
