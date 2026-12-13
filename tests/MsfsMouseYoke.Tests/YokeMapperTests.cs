using MsfsMouseYoke.Core.Control;
using MsfsMouseYoke.Core.Settings;

namespace MsfsMouseYoke.Tests;

public class YokeMapperTests
{
    private static readonly ScreenRect Area = new(0, 0, 1000, 800);

    [Fact]
    public void Center_is_neutral()
    {
        var d = YokeMapper.FromCursor(new CursorPoint(500, 400), Area, new YokeSettings());
        Assert.Equal(0, d.Roll, 6);
        Assert.Equal(0, d.Pitch, 6);
    }

    [Fact]
    public void Edges_are_full_deflection()
    {
        var settings = new YokeSettings();

        var rightBottom = YokeMapper.FromCursor(new CursorPoint(1000, 800), Area, settings);
        Assert.Equal(1, rightBottom.Roll, 6);
        Assert.Equal(1, rightBottom.Pitch, 6);

        var leftTop = YokeMapper.FromCursor(new CursorPoint(0, 0), Area, settings);
        Assert.Equal(-1, leftTop.Roll, 6);
        Assert.Equal(-1, leftTop.Pitch, 6);
    }

    [Fact]
    public void Smaller_usable_area_reaches_full_travel_sooner()
    {
        var settings = new YokeSettings { UsableArea = 0.5 };
        var d = YokeMapper.FromCursor(new CursorPoint(750, 200), Area, settings);
        Assert.Equal(1, d.Roll, 6);
        Assert.Equal(-1, d.Pitch, 6);

        var past = YokeMapper.FromCursor(new CursorPoint(990, 400), Area, settings);
        Assert.Equal(1, past.Roll, 6);
    }

    [Fact]
    public void Area_offset_is_respected()
    {
        var area = new ScreenRect(1920, 100, 1000, 800);
        var d = YokeMapper.FromCursor(new CursorPoint(2420, 500), area, new YokeSettings());
        Assert.Equal(0, d.Roll, 6);
        Assert.Equal(0, d.Pitch, 6);
    }

    [Fact]
    public void Invert_flips_each_axis()
    {
        var settings = new YokeSettings { InvertPitch = true, InvertRoll = true };
        var d = YokeMapper.FromCursor(new CursorPoint(750, 600), Area, settings);
        Assert.Equal(-0.5, d.Roll, 6);
        Assert.Equal(-0.5, d.Pitch, 6);
    }

    [Fact]
    public void Empty_area_gives_neutral()
    {
        var d = YokeMapper.FromCursor(new CursorPoint(10, 10), new ScreenRect(0, 0, 0, 0), new YokeSettings());
        Assert.Equal(YokeDeflection.Neutral, d);
    }

    [Theory]
    [InlineData(0.3, -0.6)]
    [InlineData(-0.9, 0.2)]
    [InlineData(0.0, 0.75)]
    public void ToCursor_reverses_FromCursor(double roll, double pitch)
    {
        var settings = new YokeSettings { Deadzone = 0.1, Curve = 2.0, InvertPitch = true, UsableArea = 0.8 };
        var target = new YokeDeflection(roll, pitch);

        var cursor = YokeMapper.ToCursor(target, Area, settings);
        var back = YokeMapper.FromCursor(cursor, Area, settings);

        // Rounding to whole pixels costs a little accuracy.
        Assert.Equal(roll, back.Roll, tolerance: 0.01);
        Assert.Equal(pitch, back.Pitch, tolerance: 0.01);
    }

    [Fact]
    public void ToCursor_stays_inside_the_area()
    {
        var cursor = YokeMapper.ToCursor(new YokeDeflection(1, 1), Area, new YokeSettings());
        Assert.True(Area.Contains(cursor));
    }
}
