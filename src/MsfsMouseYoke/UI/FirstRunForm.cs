using MsfsMouseYoke.Core.Settings;
using static MsfsMouseYoke.UI.FormLayout;

namespace MsfsMouseYoke.UI;

/// <summary>Shown on launch until an activation button has been picked.</summary>
internal sealed class FirstRunForm : Form
{
    private readonly AppSettings _settings;
    private readonly BindingBox _activation = new() { Width = 260 };
    private readonly CheckBox _rudder;
    private readonly CheckBox _throttle;
    private readonly Button _ok = new() { Text = "Start", DialogResult = DialogResult.OK, AutoSize = true, Enabled = false };

    public FirstRunForm(AppSettings settings)
    {
        _settings = settings.Clone();

        Text = "Set up MSFS Mouse Yoke";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        Font = SystemFonts.MessageBoxFont ?? Font;

        _rudder = Check("Hold the left mouse button to steer the rudder", _settings.Rudder.Enabled);
        _throttle = Check("Use the scroll wheel for the throttle", _settings.Throttle.Enabled);
        _activation.BindingChanged += (_, _) => _ok.Enabled = !_activation.Binding.IsNone;

        var grid = Grid();
        AddWide(grid, new Label
        {
            Text = "Pick the key or mouse button that turns mouse yoke on and off in the simulator.",
            AutoSize = true,
            MaximumSize = new Size(440, 0),
        });
        AddRow(grid, "Activation button:", _activation);
        AddWide(grid, Note("Click the box, then press it. The middle button or a thumb button is a good choice, since the left button is used for the rudder."));
        AddWide(grid, _rudder);
        AddWide(grid, _throttle);
        AddWide(grid, Note("Everything here can be changed later under Settings."));

        var later = new Button { Text = "Later", DialogResult = DialogResult.Cancel, AutoSize = true };
        _ok.Click += OnOk;
        AcceptButton = _ok;
        CancelButton = later;
        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            FlowDirection = FlowDirection.RightToLeft,
            AutoSize = true,
            Padding = new Padding(8),
        };
        buttons.Controls.Add(later);
        buttons.Controls.Add(_ok);

        Controls.Add(grid);
        Controls.Add(buttons);
    }

    public AppSettings Result => _settings;

    private void OnOk(object? sender, EventArgs e)
    {
        // The binding box never records the left button, so it cannot clash with the default rudder button.
        _settings.Activation = _activation.Binding;
        _settings.Rudder.Enabled = _rudder.Checked;
        _settings.Throttle.Enabled = _throttle.Checked;
        _settings.Normalize();
    }
}
