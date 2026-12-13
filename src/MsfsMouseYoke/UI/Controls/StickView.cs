using System.Windows;
using System.Windows.Media;

namespace MsfsMouseYoke.UI.Controls;

/// <summary>
/// Top-down view of the yoke: a dot that moves right with roll and down
/// as the yoke is pulled back, the same way the mouse moves.
/// </summary>
public sealed class StickView : FrameworkElement
{
    public static readonly DependencyProperty RollProperty = DependencyProperty.Register(
        nameof(Roll), typeof(double), typeof(StickView), new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty PitchProperty = DependencyProperty.Register(
        nameof(Pitch), typeof(double), typeof(StickView), new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty IsActiveProperty = DependencyProperty.Register(
        nameof(IsActive), typeof(bool), typeof(StickView), new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));

    private static readonly Brush Track = Frozen(new SolidColorBrush(Color.FromRgb(0x20, 0x20, 0x20)));
    private static readonly Pen Border = Frozen(new Pen(Frozen(new SolidColorBrush(Color.FromRgb(0x3C, 0x3C, 0x3C))), 1));
    private static readonly Pen Grid = Frozen(new Pen(Frozen(new SolidColorBrush(Color.FromRgb(0x36, 0x36, 0x36))), 1));
    private static readonly Brush ActiveDot = Frozen(new SolidColorBrush(Color.FromRgb(0x4C, 0xC2, 0xFF)));
    private static readonly Brush ActiveGlow = Frozen(new SolidColorBrush(Color.FromArgb(0x40, 0x4C, 0xC2, 0xFF)));
    private static readonly Brush IdleDot = Frozen(new SolidColorBrush(Color.FromRgb(0x8A, 0x8A, 0x8A)));

    public double Roll
    {
        get => (double)GetValue(RollProperty);
        set => SetValue(RollProperty, value);
    }

    public double Pitch
    {
        get => (double)GetValue(PitchProperty);
        set => SetValue(PitchProperty, value);
    }

    public bool IsActive
    {
        get => (bool)GetValue(IsActiveProperty);
        set => SetValue(IsActiveProperty, value);
    }

    protected override void OnRender(DrawingContext dc)
    {
        double size = Math.Min(ActualWidth, ActualHeight);
        if (size <= 0)
            return;

        var box = new Rect((ActualWidth - size) / 2, (ActualHeight - size) / 2, size, size);
        var center = new Point(box.Left + size / 2, box.Top + size / 2);
        double corner = size * 0.08;
        double dot = Math.Max(3, size * 0.05);
        double reach = size / 2 - dot - size * 0.04;

        dc.DrawRoundedRectangle(Track, Border, box, corner, corner);
        dc.DrawLine(Grid, new Point(box.Left + corner, center.Y), new Point(box.Right - corner, center.Y));
        dc.DrawLine(Grid, new Point(center.X, box.Top + corner), new Point(center.X, box.Bottom - corner));
        dc.DrawEllipse(null, Grid, center, reach / 2, reach / 2);

        var p = new Point(
            center.X + Math.Clamp(Roll, -1, 1) * reach,
            center.Y + Math.Clamp(Pitch, -1, 1) * reach);
        if (IsActive)
            dc.DrawEllipse(ActiveGlow, null, p, dot * 2.2, dot * 2.2);
        dc.DrawEllipse(IsActive ? ActiveDot : IdleDot, null, p, dot, dot);
    }

    private static T Frozen<T>(T freezable) where T : Freezable
    {
        freezable.Freeze();
        return freezable;
    }
}
