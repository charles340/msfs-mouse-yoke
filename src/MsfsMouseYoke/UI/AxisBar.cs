using System.Globalization;

namespace MsfsMouseYoke.UI;

/// <summary>
/// Horizontal bar for one control. Two-way axes fill out from the middle;
/// the throttle fills from the left.
/// </summary>
internal sealed class AxisBar : Control
{
    private double _value;

    public AxisBar()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
            | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
        Height = 22;
    }

    public string Caption { get; set; } = "";

    /// <summary>True for 0..1 values like the throttle, false for -1..1.</summary>
    public bool OneSided { get; set; }

    public bool Dimmed { get; set; }

    public double Value
    {
        get => _value;
        set
        {
            double clamped = Math.Clamp(value, OneSided ? 0 : -1, 1);
            if (clamped == _value)
                return;
            _value = clamped;
            Invalidate();
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        var bounds = new Rectangle(0, 0, Width - 1, Height - 1);
        g.Clear(SystemColors.Window);

        Color fill = Dimmed ? SystemColors.ControlDark : Color.FromArgb(0, 120, 215);
        int middle = bounds.Width / 2;
        Rectangle bar;
        if (OneSided)
        {
            bar = new Rectangle(0, 0, (int)Math.Round(bounds.Width * _value), bounds.Height);
        }
        else
        {
            int length = (int)Math.Round(middle * Math.Abs(_value));
            bar = _value >= 0
                ? new Rectangle(middle, 0, length, bounds.Height)
                : new Rectangle(middle - length, 0, length, bounds.Height);
        }

        using (var brush = new SolidBrush(Color.FromArgb(90, fill)))
            g.FillRectangle(brush, bar);

        if (!OneSided)
        {
            using var pen = new Pen(SystemColors.ControlDark);
            g.DrawLine(pen, middle, 0, middle, bounds.Height);
        }
        g.DrawRectangle(SystemPens.ControlDark, bounds);

        string percent = (_value * 100).ToString(OneSided ? "0" : "+0;-0;0", CultureInfo.InvariantCulture) + "%";
        TextRenderer.DrawText(g, Caption, Font, new Rectangle(6, 0, bounds.Width, bounds.Height),
            SystemColors.ControlText, TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
        TextRenderer.DrawText(g, percent, Font, new Rectangle(0, 0, bounds.Width - 6, bounds.Height),
            SystemColors.ControlText, TextFormatFlags.VerticalCenter | TextFormatFlags.Right);
    }
}
