using System.Windows.Forms;

namespace MsfsMouseYoke.UI;

/// <summary>The icon next to the clock. WPF has none, so this one comes from Windows Forms.</summary>
internal sealed class TrayIcon : IDisposable
{
    private readonly NotifyIcon _icon;
    private readonly System.Drawing.Icon? _image;
    private bool? _active;
    private bool _hintShown;

    public TrayIcon(Action open, Action exit)
    {
        var menu = new ContextMenuStrip();
        menu.Items.Add("Open MSFS Mouse Yoke", null, (_, _) => open());
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Exit", null, (_, _) => exit());

        _image = LoadIcon();
        _icon = new NotifyIcon
        {
            Icon = _image ?? System.Drawing.SystemIcons.Application,
            Text = "MSFS Mouse Yoke",
            ContextMenuStrip = menu,
            Visible = true,
        };
        _icon.MouseClick += (_, e) =>
        {
            if (e.Button == MouseButtons.Left)
                open();
        };
    }

    public void SetActive(bool active)
    {
        if (_active == active)
            return;
        _active = active;
        _icon.Text = active ? "MSFS Mouse Yoke: on" : "MSFS Mouse Yoke: off";
    }

    /// <summary>Says once per run where the window went.</summary>
    public void ShowHiddenHint()
    {
        if (_hintShown)
            return;
        _hintShown = true;
        _icon.ShowBalloonTip(4000, "MSFS Mouse Yoke is still running",
            "Click this icon to open it again. Exit from its menu.", ToolTipIcon.None);
    }

    public void Dispose()
    {
        _icon.Visible = false;
        _icon.Dispose();
        _image?.Dispose();
    }

    private static System.Drawing.Icon? LoadIcon()
    {
        var resource = System.Windows.Application.GetResourceStream(new Uri("pack://application:,,,/app.ico"));
        if (resource is null)
            return null;
        using var stream = resource.Stream;
        return new System.Drawing.Icon(stream, SystemInformation.SmallIconSize);
    }
}
