using System.Windows;
using System.Windows.Media;

namespace MsfsMouseYoke.UI.Controls;

/// <summary>
/// A thin bar for one control axis. Two-sided axes fill out from the
/// middle; the throttle fills from the left.
/// </summary>
public sealed class AxisMeter : FrameworkElement
{
    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
        nameof(Value), typeof(double), typeof(AxisMeter), new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty TwoSidedProperty = DependencyProperty.Register(
        nameof(TwoSided), typeof(bool), typeof(AxisMeter), new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsRender));

    private static readonly Brush Track = Frozen(new SolidColorBrush(Color.FromRgb(0x1E, 0x1E, 0x1E)));
    private static readonly Brush ActiveFill = Frozen(new SolidColorBrush(Color.FromRgb(0x4C, 0xC2, 0xFF)));
    private static readonly Brush DimFill = Frozen(new SolidColorBrush(Color.FromRgb(0x55, 0x55, 0x55)));
    private static readonly Pen Tick = Frozen(new Pen(Frozen(new SolidColorBrush(Color.FromRgb(0x70, 0x70, 0x70))), 1));

    public AxisMeter()
    {
        MinHeight = 6;
        // Turned off controls are drawn in gray.
        IsEnabledChanged += (_, _) => InvalidateVisual();
    }

    private Brush Fill => IsEnabled ? ActiveFill : DimFill;

    public double Value
    {
        get => (double)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    public bool TwoSided
    {
        get => (bool)GetValue(TwoSidedProperty);
        set => SetValue(TwoSidedProperty, value);
    }

    protected override void OnRender(DrawingContext dc)
    {
        double w = ActualWidth;
        double h = Math.Min(ActualHeight, 8);
        if (w <= 0 || h <= 0)
            return;

        double top = (ActualHeight - h) / 2;
        double r = h / 2;
        dc.DrawRoundedRectangle(Track, null, new Rect(0, top, w, h), r, r);

        if (TwoSided)
        {
            double v = Math.Clamp(Value, -1, 1);
            double mid = w / 2;
            double end = mid + v * mid;
            var bar = new Rect(Math.Min(mid, end), top, Math.Abs(end - mid), h);
            if (bar.Width > 0.5)
                dc.DrawRoundedRectangle(Fill, null, bar, r, r);
            dc.DrawLine(Tick, new Point(mid, top - 3), new Point(mid, top + h + 3));
        }
        else
        {
            double v = Math.Clamp(Value, 0, 1);
            if (v * w > 0.5)
                dc.DrawRoundedRectangle(Fill, null, new Rect(0, top, v * w, h), r, r);
        }
    }

    private static T Frozen<T>(T freezable) where T : Freezable
    {
        freezable.Freeze();
        return freezable;
    }
}
