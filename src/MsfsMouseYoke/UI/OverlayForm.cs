using System.Drawing.Text;
using System.Globalization;
using MsfsMouseYoke.Core.Control;
using static MsfsMouseYoke.Native.User32;

namespace MsfsMouseYoke.UI;

/// <summary>
/// The on-screen indicator from BetterMouseYoke: magenta text in the top
/// left corner while mouse yoke is on, and two green bars either side of
/// the cursor marking full rudder while the rudder button is held. The
/// window lets clicks through and never takes focus.
/// </summary>
internal sealed class OverlayForm : Form
{
    // Anything painted in this color is see-through.
    private static readonly Color Transparent = Color.FromArgb(1, 0, 1);
    private static readonly Color Magenta = Color.FromArgb(255, 0, 255);
    private static readonly Color Green = Color.FromArgb(0, 255, 0);

    private readonly Font _font = new("Segoe UI", 20, FontStyle.Bold, GraphicsUnit.Pixel);
    private ScreenRect _area;
    private State _state;

    public OverlayForm()
    {
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        AutoScaleMode = AutoScaleMode.None;
        BackColor = Transparent;
        TransparencyKey = Transparent;
        DoubleBuffered = true;
    }

    protected override bool ShowWithoutActivation => true;

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= WS_EX_LAYERED | WS_EX_TRANSPARENT | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE | WS_EX_TOPMOST;
            return cp;
        }
    }

    public void UpdateFrom(FlightController flight, bool enabled, bool showThrottle)
    {
        if (!enabled || !flight.YokeActive || flight.ActiveArea.IsEmpty)
        {
            if (Visible)
                Hide();
            return;
        }

        if (flight.ActiveArea != _area)
        {
            _area = flight.ActiveArea;
            Bounds = new Rectangle(_area.Left, _area.Top, _area.Width, _area.Height);
        }

        var state = new State(
            flight.RudderHeld,
            flight.RudderAnchor,
            flight.Settings.Rudder.DeflectionDistance,
            showThrottle ? (int)Math.Round(flight.Throttle * 100) : -1);
        if (state != _state)
        {
            _state = state;
            Invalidate();
        }

        if (!Visible)
            Show();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        // Anti-aliased edges would blend with the key color and leave a fringe.
        g.TextRenderingHint = TextRenderingHint.SingleBitPerPixelGridFit;

        string label = _state.Rudder ? "MOUSE RUDDER CONTROL" : "MOUSE YOKE CONTROL";
        using (var brush = new SolidBrush(Magenta))
        {
            g.DrawString(label, _font, brush, 20, 20);
            if (_state.ThrottlePercent >= 0)
            {
                string throttle = "THROTTLE " + _state.ThrottlePercent.ToString(CultureInfo.InvariantCulture) + "%";
                g.DrawString(throttle, _font, brush, 20, 48);
            }
        }

        if (_state.Rudder)
        {
            int x = _state.Anchor.X - _area.Left;
            int y = _state.Anchor.Y - _area.Top;
            using var brush = new SolidBrush(Green);
            g.FillRectangle(brush, x - _state.Distance - 1, y - 12, 3, 24);
            g.FillRectangle(brush, x + _state.Distance - 1, y - 12, 3, 24);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            _font.Dispose();
        base.Dispose(disposing);
    }

    private readonly record struct State(bool Rudder, CursorPoint Anchor, int Distance, int ThrottlePercent);
}
