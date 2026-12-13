using MsfsMouseYoke.Core.Control;
using MsfsMouseYoke.Core.Settings;

namespace MsfsMouseYoke.Tests;

public class ThrottleControllerTests
{
    [Fact]
    public void One_notch_moves_one_step()
    {
        var throttle = new ThrottleController(new ThrottleSettings { StepPercent = 5 });

        Assert.True(throttle.OnWheel(120));
        Assert.Equal(0.05, throttle.Position, 6);

        throttle.OnWheel(-120);
        Assert.Equal(0.0, throttle.Position, 6);
    }

    [Fact]
    public void Smooth_scroll_moves_a_fraction_of_a_step()
    {
        var throttle = new ThrottleController(new ThrottleSettings { StepPercent = 10 });
        throttle.OnWheel(30);
        Assert.Equal(0.025, throttle.Position, 6);
    }

    [Fact]
    public void Position_is_clamped_and_reports_no_change_at_the_stops()
    {
        var throttle = new ThrottleController(new ThrottleSettings { StepPercent = 25 });

        Assert.False(throttle.OnWheel(-120));
        Assert.Equal(0.0, throttle.Position);

        for (int i = 0; i < 10; i++)
            throttle.OnWheel(120);
        Assert.Equal(1.0, throttle.Position);
        Assert.False(throttle.OnWheel(120));
    }

    [Fact]
    public void Invert_flips_the_wheel()
    {
        var throttle = new ThrottleController(new ThrottleSettings { StepPercent = 5, InvertWheel = true });
        throttle.Sync(0.5);
        throttle.OnWheel(120);
        Assert.Equal(0.45, throttle.Position, 6);
    }

    [Fact]
    public void Sync_clamps_and_ignores_garbage()
    {
        var throttle = new ThrottleController(new ThrottleSettings());
        throttle.Sync(1.3);
        Assert.Equal(1.0, throttle.Position);

        throttle.Sync(double.NaN);
        Assert.Equal(1.0, throttle.Position);
    }
}
