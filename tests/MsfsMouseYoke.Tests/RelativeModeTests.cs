using MsfsMouseYoke.Core.Control;
using MsfsMouseYoke.Core.Input;
using MsfsMouseYoke.Core.Settings;
using MsfsMouseYoke.Core.Sim;

namespace MsfsMouseYoke.Tests;

public class RelativeModeTests
{
    private static Rig RelativeRig(Action<AppSettings>? configure = null) => new(s =>
    {
        s.MouseMode = MouseMode.Relative;
        s.Yoke.MouseTravel = 500;
        configure?.Invoke(s);
    });

    [Fact]
    public void Activating_parks_the_cursor_in_the_middle_and_deactivating_puts_it_back()
    {
        var rig = RelativeRig();
        rig.MoveTo(900, 100);

        rig.Flight.Activate();
        Assert.Equal(new CursorPoint(500, 400), rig.Cursor.Position);

        rig.Flight.Deactivate();
        Assert.Equal(new CursorPoint(900, 100), rig.Cursor.Position);
    }

    [Fact]
    public void Mouse_movement_moves_the_yoke()
    {
        var rig = RelativeRig();
        rig.Flight.Activate();

        rig.Flight.OnMouseMove(250, -125);
        rig.Flight.Tick(0.016);

        Assert.Equal(8192, rig.Sim.GetAxis(SimAxis.Ailerons));
        Assert.Equal(-4096, rig.Sim.GetAxis(SimAxis.Elevator));
    }

    [Fact]
    public void Movement_adds_up_and_stops_at_full_deflection()
    {
        var rig = RelativeRig();
        rig.Flight.Activate();

        for (int i = 0; i < 20; i++)
            rig.Flight.OnMouseMove(100, 0);
        rig.Flight.Tick(0.016);
        Assert.Equal(AxisMath.AxisMax, rig.Sim.GetAxis(SimAxis.Ailerons));

        // No travel is wasted past the stop: moving back starts at once.
        rig.Flight.OnMouseMove(-250, 0);
        rig.Flight.Tick(0.016);
        Assert.Equal(8192, rig.Sim.GetAxis(SimAxis.Ailerons));
    }

    [Fact]
    public void Movement_is_ignored_while_off()
    {
        var rig = RelativeRig();
        rig.Flight.OnMouseMove(250, 250);
        rig.Flight.Activate();
        rig.Flight.Tick(0.016);

        Assert.Equal(0, rig.Sim.GetAxis(SimAxis.Ailerons));
    }

    [Fact]
    public void Yoke_carries_on_from_where_it_was_after_switching_back_on()
    {
        var rig = RelativeRig();
        rig.Flight.Activate();
        rig.Flight.OnMouseMove(250, 0);
        rig.Flight.Tick(0.016);
        rig.Flight.Deactivate();

        rig.Flight.Activate();
        rig.Flight.OnMouseMove(50, 0);
        rig.Flight.Tick(0.016);

        Assert.Equal(AxisMath.ToAxis(0.6), rig.Sim.GetAxis(SimAxis.Ailerons));
    }

    [Fact]
    public void Carry_on_works_with_a_curve_and_inverted_axes()
    {
        var rig = RelativeRig(s =>
        {
            s.Yoke.Curve = 2.0;
            s.Yoke.InvertRoll = true;
        });
        rig.Flight.Activate();
        rig.Flight.OnMouseMove(250, 0);
        rig.Flight.Tick(0.016);
        double roll = rig.Flight.Yoke.Roll;
        rig.Flight.Deactivate();

        rig.Flight.Activate();
        rig.Flight.Tick(0.016);

        Assert.Equal(-0.25, roll, 3);
        Assert.Equal(roll, rig.Flight.Yoke.Roll, 3);
    }

    [Fact]
    public void Holding_the_rudder_button_steers_the_rudder_and_holds_the_yoke()
    {
        var rig = RelativeRig();
        rig.Flight.Activate();
        rig.Flight.OnMouseMove(250, 0);
        rig.Flight.Tick(0.016);

        rig.Flight.SetRudderHeld(true);
        rig.Flight.OnMouseMove(-100, 80);
        rig.Flight.Tick(0.016);

        Assert.Equal(-0.5, rig.Flight.Rudder, 3);
        Assert.Equal(8192, rig.Sim.GetAxis(SimAxis.Ailerons));
        Assert.Equal(0, rig.Sim.GetAxis(SimAxis.Elevator));
        // The cursor stays parked the whole time.
        Assert.Equal(new CursorPoint(500, 400), rig.Cursor.Position);

        rig.Flight.SetRudderHeld(false);
        rig.Flight.OnMouseMove(0, 250);
        rig.Flight.Tick(0.016);
        Assert.Equal(8192, rig.Sim.GetAxis(SimAxis.Elevator));
    }

    [Fact]
    public void Rudder_stops_at_the_deflection_distance()
    {
        var rig = RelativeRig(s => s.Rudder.DeflectionDistance = 200);
        rig.Flight.Activate();
        rig.Flight.SetRudderHeld(true);

        rig.Flight.OnMouseMove(900, 0);
        Assert.Equal(1.0, rig.Flight.Rudder);

        rig.Flight.OnMouseMove(-100, 0);
        Assert.Equal(0.5, rig.Flight.Rudder, 3);
    }

    [Fact]
    public void Pressing_the_rudder_button_again_carries_on_from_the_current_rudder()
    {
        var rig = RelativeRig(s => s.Rudder.ReturnToCenter = false);
        rig.Flight.Activate();
        rig.Flight.SetRudderHeld(true);
        rig.Flight.OnMouseMove(100, 0);
        rig.Flight.SetRudderHeld(false);

        rig.Flight.SetRudderHeld(true);
        rig.Flight.OnMouseMove(50, 0);

        Assert.Equal(0.75, rig.Flight.Rudder, 3);
    }

    [Fact]
    public void Router_captures_movement_only_while_relative_yoke_is_on()
    {
        var rig = RelativeRig();
        Assert.False(rig.Router.OnMouseMove(10, 0));

        rig.Click(MouseButton.Middle);
        Assert.True(rig.Router.OnMouseMove(10, 0));

        rig.Click(MouseButton.Middle);
        Assert.False(rig.Router.OnMouseMove(10, 0));
    }

    [Fact]
    public void Absolute_mode_never_captures_movement()
    {
        var rig = new Rig();
        rig.Click(MouseButton.Middle);

        Assert.True(rig.Flight.YokeActive);
        Assert.False(rig.Router.OnMouseMove(10, 0));
    }

    [Fact]
    public void Centering_resets_the_stick()
    {
        var rig = RelativeRig();
        rig.Flight.Activate();
        rig.Flight.OnMouseMove(300, 300);
        rig.Flight.Tick(0.016);

        rig.Flight.CenterControls();
        rig.Flight.Tick(0.016);

        Assert.Equal(0, rig.Sim.GetAxis(SimAxis.Ailerons));
        Assert.Equal(0, rig.Sim.GetAxis(SimAxis.Elevator));
        Assert.Equal(new CursorPoint(500, 400), rig.Cursor.Position);
    }

    [Fact]
    public void Changing_mouse_mode_while_flying_switches_mouse_yoke_off()
    {
        var rig = RelativeRig();
        rig.MoveTo(100, 100);
        rig.Flight.Activate();

        var changed = rig.Settings.Clone();
        changed.MouseMode = MouseMode.Absolute;
        rig.Flight.ApplySettings(changed);

        Assert.False(rig.Flight.YokeActive);
        Assert.Equal(new CursorPoint(100, 100), rig.Cursor.Position);
    }

    [Fact]
    public void Escape_switches_mouse_yoke_off_and_still_reaches_the_simulator()
    {
        var rig = RelativeRig();
        rig.Click(MouseButton.Middle);

        bool swallowed = rig.Router.OnKey(InputRouter.EscapeKey, true, KeyModifiers.None);

        Assert.False(swallowed);
        Assert.False(rig.Flight.YokeActive);
    }

    [Fact]
    public void Escape_as_the_activation_key_still_toggles()
    {
        var rig = RelativeRig(s => s.Activation = InputBinding.ForKey(InputRouter.EscapeKey));

        Assert.True(rig.Router.OnKey(InputRouter.EscapeKey, true, KeyModifiers.None));
        rig.Router.OnKey(InputRouter.EscapeKey, false, KeyModifiers.None);
        Assert.True(rig.Flight.YokeActive);

        rig.Router.OnKey(InputRouter.EscapeKey, true, KeyModifiers.None);
        Assert.False(rig.Flight.YokeActive);
    }
}
