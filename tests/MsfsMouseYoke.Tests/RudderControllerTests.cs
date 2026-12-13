using MsfsMouseYoke.Core.Control;
using MsfsMouseYoke.Core.Settings;

namespace MsfsMouseYoke.Tests;

public class RudderControllerTests
{
    private static RudderController Create(Action<RudderSettings>? configure = null)
    {
        var settings = new RudderSettings { DeflectionDistance = 100, ReturnSpeed = 2.0 };
        configure?.Invoke(settings);
        return new RudderController(settings);
    }

    [Fact]
    public void Sideways_travel_sets_deflection()
    {
        var rudder = Create();
        rudder.Begin(new CursorPoint(500, 300));

        rudder.Update(new CursorPoint(550, 320));
        Assert.Equal(0.5, rudder.Deflection, 6);

        rudder.Update(new CursorPoint(470, 300));
        Assert.Equal(-0.3, rudder.Deflection, 6);
    }

    [Fact]
    public void Deflection_is_capped_at_the_distance()
    {
        var rudder = Create();
        rudder.Begin(new CursorPoint(500, 300));
        rudder.Update(new CursorPoint(900, 300));
        Assert.Equal(1, rudder.Deflection, 6);
    }

    [Fact]
    public void End_returns_the_anchor()
    {
        var rudder = Create();
        rudder.Begin(new CursorPoint(123, 456));
        rudder.Update(new CursorPoint(200, 456));

        Assert.Equal(new CursorPoint(123, 456), rudder.End());
        Assert.False(rudder.Holding);
    }

    [Fact]
    public void Releases_back_to_center_over_time()
    {
        var rudder = Create();
        rudder.Begin(new CursorPoint(0, 0));
        rudder.Update(new CursorPoint(100, 0));
        rudder.End();

        rudder.Tick(0.25);
        Assert.Equal(0.5, rudder.Deflection, 6);

        rudder.Tick(1.0);
        Assert.True(rudder.IsCentered);
    }

    [Fact]
    public void Stays_put_when_return_is_off()
    {
        var rudder = Create(s => s.ReturnToCenter = false);
        rudder.Begin(new CursorPoint(0, 0));
        rudder.Update(new CursorPoint(-60, 0));
        rudder.End();

        rudder.Tick(5.0);
        Assert.Equal(-0.6, rudder.Deflection, 6);
    }

    [Fact]
    public void Does_not_return_while_held()
    {
        var rudder = Create();
        rudder.Begin(new CursorPoint(0, 0));
        rudder.Update(new CursorPoint(100, 0));
        rudder.Tick(1.0);
        Assert.Equal(1, rudder.Deflection, 6);
    }

    [Fact]
    public void Align_cursor_offsets_by_the_current_deflection()
    {
        var rudder = Create(s => s.ReturnToCenter = false);
        rudder.Begin(new CursorPoint(0, 0));
        rudder.Update(new CursorPoint(40, 0));
        rudder.End();

        var warp = rudder.Begin(new CursorPoint(300, 200));
        Assert.Equal(new CursorPoint(340, 200), warp);

        // The anchor stays at the real press point, so the deflection carries on.
        rudder.Update(warp!.Value);
        Assert.Equal(0.4, rudder.Deflection, 6);
    }

    [Fact]
    public void No_warp_when_centered_or_align_is_off()
    {
        var rudder = Create();
        Assert.Null(rudder.Begin(new CursorPoint(10, 10)));

        var unaligned = Create(s => { s.AlignCursor = false; s.ReturnToCenter = false; });
        unaligned.Begin(new CursorPoint(0, 0));
        unaligned.Update(new CursorPoint(50, 0));
        unaligned.End();
        Assert.Null(unaligned.Begin(new CursorPoint(0, 0)));
    }
}
