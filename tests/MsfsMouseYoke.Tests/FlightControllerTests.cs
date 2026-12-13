using MsfsMouseYoke.Core.Control;
using MsfsMouseYoke.Core.Sim;

namespace MsfsMouseYoke.Tests;

public class FlightControllerTests
{
    [Fact]
    public void Nothing_is_sent_while_inactive()
    {
        var rig = new Rig();
        rig.MoveTo(900, 100);
        rig.Flight.Tick(0.016);

        Assert.Equal(0, rig.Sim.AxisWrites);
    }

    [Fact]
    public void Active_yoke_follows_the_cursor()
    {
        var rig = new Rig();
        rig.Flight.Activate();

        rig.MoveTo(750, 600);
        rig.Flight.Tick(0.016);

        Assert.Equal(8192, rig.Sim.GetAxis(SimAxis.Ailerons));
        Assert.Equal(8192, rig.Sim.GetAxis(SimAxis.Elevator));
        Assert.Equal(0, rig.Sim.GetAxis(SimAxis.Rudder));
    }

    [Fact]
    public void Unchanged_values_are_not_resent()
    {
        var rig = new Rig();
        rig.Flight.Activate();
        rig.Flight.Tick(0.016);
        int writes = rig.Sim.AxisWrites;

        rig.Flight.Tick(0.016);
        rig.Flight.Tick(0.016);

        Assert.Equal(writes, rig.Sim.AxisWrites);
    }

    [Fact]
    public void Values_are_resent_after_a_reconnect()
    {
        var rig = new Rig();
        rig.Flight.Activate();
        rig.Flight.Tick(0.016);

        rig.Sim.SetConnected(false);
        rig.Sim.SetConnected(true);
        int writes = rig.Sim.AxisWrites;
        rig.Flight.Tick(0.016);

        Assert.True(rig.Sim.AxisWrites > writes);
    }

    [Fact]
    public void Activating_puts_the_cursor_where_the_yoke_was_left()
    {
        var rig = new Rig();
        rig.Flight.Activate();
        rig.MoveTo(250, 200);
        rig.Flight.Tick(0.016);
        rig.Flight.Deactivate();

        rig.MoveTo(10, 10);
        rig.Flight.Activate();

        Assert.Equal(new CursorPoint(250, 200), rig.Cursor.Position);
    }

    [Fact]
    public void Align_can_be_turned_off()
    {
        var rig = new Rig(s => s.AlignCursorOnActivate = false);
        rig.MoveTo(10, 10);
        rig.Flight.Activate();
        Assert.Empty(rig.Cursor.Moves);
    }

    [Fact]
    public void Rudder_mode_freezes_the_yoke_and_restores_the_cursor()
    {
        var rig = new Rig(s => s.Rudder.DeflectionDistance = 100);
        rig.Flight.Activate();
        rig.MoveTo(600, 400);
        rig.Flight.Tick(0.016);
        int? aileronsBefore = rig.Sim.GetAxis(SimAxis.Ailerons);

        rig.Flight.SetRudderHeld(true);
        rig.MoveTo(650, 450);
        rig.Flight.Tick(0.016);

        Assert.Equal(8192, rig.Sim.GetAxis(SimAxis.Rudder));
        Assert.Equal(aileronsBefore, rig.Sim.GetAxis(SimAxis.Ailerons));

        rig.Flight.SetRudderHeld(false);
        Assert.Equal(new CursorPoint(600, 400), rig.Cursor.Position);
    }

    [Fact]
    public void Rudder_returns_to_center_after_mouse_yoke_is_off()
    {
        var rig = new Rig(s => s.Rudder.DeflectionDistance = 100);
        rig.Flight.Activate();
        rig.Flight.SetRudderHeld(true);
        rig.MoveTo(600, 400);
        rig.Flight.Tick(0.016);
        rig.Flight.Deactivate();

        rig.Flight.Tick(1.0);

        Assert.Equal(0, rig.Sim.GetAxis(SimAxis.Rudder));
        Assert.False(rig.Flight.RudderHeld);
    }

    [Fact]
    public void Inverted_rudder_is_sent_flipped()
    {
        var rig = new Rig(s => { s.Rudder.DeflectionDistance = 100; s.Rudder.Invert = true; });
        rig.Flight.Activate();
        rig.Flight.SetRudderHeld(true);
        rig.MoveTo(600, 400);
        rig.Flight.Tick(0.016);

        Assert.Equal(-16383, rig.Sim.GetAxis(SimAxis.Rudder));
    }

    [Fact]
    public void Disabled_rudder_is_never_touched()
    {
        var rig = new Rig(s => s.Rudder.Enabled = false);
        rig.Flight.Activate();
        rig.Flight.SetRudderHeld(true);
        rig.Flight.Tick(0.016);

        Assert.False(rig.Flight.RudderHeld);
        Assert.Null(rig.Sim.GetAxis(SimAxis.Rudder));
    }

    [Fact]
    public void Center_on_deactivate_zeroes_the_controls()
    {
        var rig = new Rig(s => s.CenterOnDeactivate = true);
        rig.Flight.Activate();
        rig.MoveTo(1000, 0);
        rig.Flight.Tick(0.016);

        rig.Flight.Deactivate();

        Assert.Equal(0, rig.Sim.GetAxis(SimAxis.Ailerons));
        Assert.Equal(0, rig.Sim.GetAxis(SimAxis.Elevator));
    }

    [Fact]
    public void Wheel_moves_throttle_only_when_enabled()
    {
        var off = new Rig();
        off.Flight.Activate();
        Assert.False(off.Flight.OnWheel(120));

        var on = new Rig(s => s.Throttle.Enabled = true);
        Assert.False(on.Flight.OnWheel(120));
        on.Flight.Activate();
        Assert.True(on.Flight.OnWheel(120));
        Assert.Equal(AxisMath.ToThrottle(0.05), on.Sim.GetAxis(SimAxis.Throttle));
    }

    [Fact]
    public void Wheel_can_work_without_mouse_yoke()
    {
        var rig = new Rig(s => { s.Throttle.Enabled = true; s.Throttle.OnlyWhileYokeActive = false; });
        Assert.True(rig.Flight.OnWheel(240));
        Assert.Equal(0.1, rig.Flight.Throttle, 6);
    }

    [Fact]
    public void Throttle_follows_the_sim_except_right_after_scrolling()
    {
        var rig = new Rig(s => s.Throttle.Enabled = true);
        rig.Sim.ReportThrottle(0.6);
        Assert.Equal(0.6, rig.Flight.Throttle, 6);

        rig.Flight.Activate();
        rig.Flight.OnWheel(120);
        rig.Sim.ReportThrottle(0.6);
        Assert.Equal(0.65, rig.Flight.Throttle, 6);

        rig.Flight.Tick(FlightController.ThrottleSyncHoldoffSeconds + 0.1);
        rig.Sim.ReportThrottle(0.3);
        Assert.Equal(0.3, rig.Flight.Throttle, 6);
    }

    [Fact]
    public void Center_controls_moves_the_cursor_to_the_middle_when_active()
    {
        var rig = new Rig();
        rig.Flight.Activate();
        rig.MoveTo(100, 100);
        rig.Flight.Tick(0.016);

        Assert.True(rig.Flight.RunAppAction("app:center-controls"));

        Assert.Equal(new CursorPoint(500, 400), rig.Cursor.Position);
        Assert.Equal(0, rig.Sim.GetAxis(SimAxis.Ailerons));
    }

    [Fact]
    public void Unknown_app_action_is_rejected()
    {
        Assert.False(new Rig().Flight.RunAppAction("app:nope"));
    }
}
