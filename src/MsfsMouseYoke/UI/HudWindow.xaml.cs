using System.Globalization;
using System.Windows;
using System.Windows.Interop;
using MsfsMouseYoke.Core.Control;
using MsfsMouseYoke.Core.Settings;
using MsfsMouseYoke.Engine;
using static MsfsMouseYoke.Native.User32;

namespace MsfsMouseYoke.UI;

/// <summary>
/// The on-screen indicator: a small panel at the top of the simulator while
/// mouse yoke is on. It replaces the full screen overlay of the X-Plane
/// plugin, lets clicks through and never takes focus.
/// </summary>
public partial class HudWindow : Window
{
    private const int TopMarginPixels = 24;

    private IntPtr _handle;
    private ScreenRect _placedOn;

    public HudWindow()
    {
        InitializeComponent();
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        _handle = new WindowInteropHelper(this).Handle;
        long style = GetWindowLongPtrW(_handle, GWL_EXSTYLE).ToInt64();
        style |= WS_EX_TRANSPARENT | WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW;
        SetWindowLongPtrW(_handle, GWL_EXSTYLE, new IntPtr(style));
    }

    internal void Update(EngineSnapshot snap, AppSettings settings)
    {
        bool show = snap.YokeActive && !snap.Area.IsEmpty && settings.Indicator switch
        {
            IndicatorMode.Always => true,
            IndicatorMode.Auto => !snap.SimFullscreen,
            _ => false,
        };

        if (!show)
        {
            if (IsVisible)
                Hide();
            _placedOn = default;
            return;
        }

        Stick.Roll = snap.Roll;
        Stick.Pitch = snap.Pitch;
        Label.Text = snap.RudderHeld ? "MOUSE RUDDER" : "MOUSE YOKE";
        RudderMeter.Value = snap.Rudder;
        RudderMeter.Visibility = settings.Rudder.Enabled ? Visibility.Visible : Visibility.Collapsed;
        Throttle.Text = settings.Throttle.Enabled
            ? "Throttle " + Math.Round(snap.Throttle * 100).ToString(CultureInfo.InvariantCulture) + " %"
            : "";
        Throttle.Visibility = settings.Throttle.Enabled ? Visibility.Visible : Visibility.Collapsed;

        if (!IsVisible)
            Show();
        if (snap.Area != _placedOn)
            Place(snap.Area);
    }

    /// <summary>Top center of the area, in physical pixels like the area itself.</summary>
    private void Place(ScreenRect area)
    {
        if (_handle == IntPtr.Zero || !GetWindowRect(_handle, out RECT rect))
            return;
        int width = rect.Right - rect.Left;
        int x = area.Left + (area.Width - width) / 2;
        int y = area.Top + TopMarginPixels;
        SetWindowPos(_handle, HWND_TOPMOST, x, y, 0, 0, SWP_NOSIZE | SWP_NOACTIVATE);
        _placedOn = area;
    }
}
