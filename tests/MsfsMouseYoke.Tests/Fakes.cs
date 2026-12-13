using MsfsMouseYoke.Core.Control;
using MsfsMouseYoke.Core.Input;
using MsfsMouseYoke.Core.Settings;
using MsfsMouseYoke.Core.Sim;

namespace MsfsMouseYoke.Tests;

internal sealed class FakeCursor : ICursor
{
    public CursorPoint Position { get; set; }

    public List<CursorPoint> Moves { get; } = new();

    public CursorPoint GetPosition() => Position;

    public void SetPosition(CursorPoint point)
    {
        Position = point;
        Moves.Add(point);
    }
}

/// <summary>Everything needed to drive the controller and router in a test.</summary>
internal sealed class Rig
{
    public static readonly ScreenRect Area = new(0, 0, 1000, 800);

    public Rig(Action<AppSettings>? configure = null)
    {
        // Most tests were written for the cursor mapping. Relative mode tests opt in.
        Settings = new AppSettings
        {
            Activation = InputBinding.ForMouse(MouseButton.Middle),
            MouseMode = MouseMode.Absolute,
        };
        configure?.Invoke(Settings);
        Settings.Normalize();

        Cursor.Position = new CursorPoint(500, 400);
        Flight = new FlightController(Sim, Cursor, () => Area, Settings);
        Actions = new ButtonActionRunner(Sim, a => Flight.RunAppAction(a));
        Router = new InputRouter(Flight, Actions, () => SimFocused, Settings);
    }

    public AppSettings Settings { get; }
    public TestModeLink Sim { get; } = new();
    public FakeCursor Cursor { get; } = new();
    public FlightController Flight { get; }
    public ButtonActionRunner Actions { get; }
    public InputRouter Router { get; }
    public bool SimFocused { get; set; } = true;

    public bool Click(MouseButton button, KeyModifiers mods = KeyModifiers.None)
    {
        bool down = Router.OnMouseButton(button, true, mods);
        bool up = Router.OnMouseButton(button, false, mods);
        return down && up;
    }

    public void MoveTo(int x, int y) => Cursor.Position = new CursorPoint(x, y);
}
