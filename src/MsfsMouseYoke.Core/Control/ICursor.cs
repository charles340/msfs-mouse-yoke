namespace MsfsMouseYoke.Core.Control;

/// <summary>Reads and moves the mouse cursor, in screen pixels.</summary>
public interface ICursor
{
    CursorPoint GetPosition();

    void SetPosition(CursorPoint point);
}
