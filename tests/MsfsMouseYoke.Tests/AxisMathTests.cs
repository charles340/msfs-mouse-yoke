using MsfsMouseYoke.Core.Control;

namespace MsfsMouseYoke.Tests;

public class AxisMathTests
{
    [Theory]
    [InlineData(0.05, 0.1, 0.0)]
    [InlineData(-0.1, 0.1, 0.0)]
    [InlineData(1.0, 0.1, 1.0)]
    [InlineData(-1.0, 0.1, -1.0)]
    [InlineData(0.55, 0.1, 0.5)]
    public void Deadzone_rescales_outside_the_band(double input, double deadzone, double expected)
    {
        Assert.Equal(expected, AxisMath.ApplyDeadzone(input, deadzone), 6);
    }

    [Fact]
    public void Zero_deadzone_leaves_value_alone()
    {
        Assert.Equal(0.3, AxisMath.ApplyDeadzone(0.3, 0));
    }

    [Theory]
    [InlineData(0.5, 0.2)]
    [InlineData(-0.8, 0.15)]
    public void Removing_deadzone_reverses_it(double value, double deadzone)
    {
        double shaped = AxisMath.ApplyDeadzone(value, deadzone);
        Assert.Equal(value, AxisMath.RemoveDeadzone(shaped, deadzone), 6);
    }

    [Fact]
    public void Curve_keeps_the_sign()
    {
        Assert.Equal(0.25, AxisMath.ApplyCurve(0.5, 2), 6);
        Assert.Equal(-0.25, AxisMath.ApplyCurve(-0.5, 2), 6);
        Assert.Equal(-0.5, AxisMath.RemoveCurve(-0.25, 2), 6);
    }

    [Fact]
    public void Curve_rejects_non_positive_exponent()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => AxisMath.ApplyCurve(0.5, 0));
    }

    [Theory]
    [InlineData(0.0, 0)]
    [InlineData(1.0, 16383)]
    [InlineData(-1.0, -16383)]
    [InlineData(2.0, 16383)]
    [InlineData(0.5, 8192)]
    public void ToAxis_scales_and_clamps(double input, int expected)
    {
        Assert.Equal(expected, AxisMath.ToAxis(input));
    }

    [Fact]
    public void ToThrottle_never_goes_negative()
    {
        Assert.Equal(0, AxisMath.ToThrottle(-0.5));
        Assert.Equal(16383, AxisMath.ToThrottle(1.0));
    }

    [Fact]
    public void Negative_values_become_twos_complement()
    {
        Assert.Equal(0xFFFFFFFFu, AxisMath.ToEventData(-1));
        Assert.Equal(16383u, AxisMath.ToEventData(16383));
    }

    [Theory]
    [InlineData(1.0, 0.0, 0.25, 0.75)]
    [InlineData(-1.0, 0.0, 0.25, -0.75)]
    [InlineData(0.1, 0.0, 0.25, 0.0)]
    [InlineData(0.5, 0.0, 0.0, 0.5)]
    public void MoveToward_steps_without_overshooting(double current, double target, double step, double expected)
    {
        Assert.Equal(expected, AxisMath.MoveToward(current, target, step), 6);
    }
}
