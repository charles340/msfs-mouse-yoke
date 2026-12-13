using MsfsMouseYoke.Core.Input;
using MsfsMouseYoke.Core.Settings;
using MsfsMouseYoke.Sim;
using static MsfsMouseYoke.UI.FormLayout;

namespace MsfsMouseYoke.UI;

internal sealed class SettingsForm : Form
{
    public static readonly Choice<MouseButton>[] RudderButtons =
    [
        new(MouseButton.Left, "Left mouse button"),
        new(MouseButton.Right, "Right mouse button"),
        new(MouseButton.Middle, "Middle mouse button"),
        new(MouseButton.Back, "Mouse back (thumb)"),
        new(MouseButton.Forward, "Mouse forward (thumb)"),
    ];

    private readonly AppSettings _settings;

    private readonly BindingBox _activation = new() { Width = 240 };
    private readonly ComboBox _mode;
    private readonly CheckBox _onlyFocused;
    private readonly CheckBox _alignCursor;
    private readonly CheckBox _centerOnOff;
    private readonly CheckBox _indicator;
    private readonly CheckBox _tray;
    private readonly CheckBox _startMinimized;
    private readonly NumericUpDown _rate;

    private readonly NumericUpDown _usableArea;
    private readonly NumericUpDown _deadzone;
    private readonly NumericUpDown _curve;
    private readonly CheckBox _invertPitch;
    private readonly CheckBox _invertRoll;

    private readonly CheckBox _rudderEnabled;
    private readonly ComboBox _rudderButton;
    private readonly NumericUpDown _rudderDistance;
    private readonly CheckBox _rudderReturn;
    private readonly NumericUpDown _rudderSpeed;
    private readonly CheckBox _rudderAlign;
    private readonly CheckBox _rudderInvert;

    private readonly CheckBox _throttleEnabled;
    private readonly NumericUpDown _throttleStep;
    private readonly CheckBox _throttleInvert;
    private readonly CheckBox _throttleOnlyYoke;

    private readonly CheckBox _actionsOnlyYoke;
    private readonly ListView _actionList = new()
    {
        View = View.Details,
        FullRowSelect = true,
        MultiSelect = false,
        HideSelection = false,
        Size = new Size(500, 220),
    };

    private readonly TextBox _simConnectPath = new() { Width = 300 };

    public SettingsForm(AppSettings settings)
    {
        _settings = settings.Clone();

        Text = "Settings";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(560, 500);
        Font = SystemFonts.MessageBoxFont ?? Font;

        var s = _settings;
        _activation.Binding = s.Activation;
        _mode = Combo<ActivationMode>(
            [
                new Choice<ActivationMode>(ActivationMode.Toggle, "Press to switch on, press again to switch off"),
                new Choice<ActivationMode>(ActivationMode.Hold, "On only while held"),
            ],
            s.ActivationMode);
        _mode.Width = 300;
        _onlyFocused = Check("Only react while MSFS is the active window", s.OnlyWhenSimFocused);
        _alignCursor = Check("When switching on, put the cursor where the yoke was left", s.AlignCursorOnActivate);
        _centerOnOff = Check("Center the yoke and rudder when switching off", s.CenterOnDeactivate);
        _indicator = Check("Show the on-screen indicator while mouse yoke is on", s.Indicator != IndicatorMode.Off);
        _tray = Check("Minimize to the notification area", s.MinimizeToTray);
        _startMinimized = Check("Start minimized", s.StartMinimized);
        _rate = Number(20, 120, s.UpdateRateHz);

        _usableArea = Number(20, 100, (decimal)(s.Yoke.UsableArea * 100));
        _deadzone = Number(0, 50, (decimal)(s.Yoke.Deadzone * 100));
        _curve = Number(1, 3, (decimal)s.Yoke.Curve, decimals: 1, step: 0.1m);
        _invertPitch = Check("Invert pitch", s.Yoke.InvertPitch);
        _invertRoll = Check("Invert roll", s.Yoke.InvertRoll);

        _rudderEnabled = Check("Hold a mouse button to steer the rudder while mouse yoke is on", s.Rudder.Enabled);
        _rudderButton = Combo(RudderButtons, s.Rudder.Button);
        _rudderDistance = Number(20, 2000, s.Rudder.DeflectionDistance, step: 10);
        _rudderReturn = Check("Ease the rudder back to center after letting go", s.Rudder.ReturnToCenter);
        _rudderSpeed = Number(0.1m, 20, (decimal)s.Rudder.ReturnSpeed, decimals: 1, step: 0.5m);
        _rudderAlign = Check("Carry on from the current rudder when the button is pressed again", s.Rudder.AlignCursor);
        _rudderInvert = Check("Invert rudder", s.Rudder.Invert);

        _throttleEnabled = Check("Use the scroll wheel for the throttle", s.Throttle.Enabled);
        _throttleStep = Number(0.5m, 25, (decimal)s.Throttle.StepPercent, decimals: 1, step: 0.5m);
        _throttleInvert = Check("Scroll toward you for more throttle", s.Throttle.InvertWheel);
        _throttleOnlyYoke = Check("Only while mouse yoke is on (the wheel works as usual otherwise)", s.Throttle.OnlyWhileYokeActive);

        _actionsOnlyYoke = Check("Only while mouse yoke is on", s.ButtonActionsOnlyWhileYokeActive);

        _simConnectPath.Text = s.SimConnectPath ?? "";

        var tabs = new TabControl { Dock = DockStyle.Fill };
        tabs.TabPages.Add(Page("General", GeneralTab()));
        tabs.TabPages.Add(Page("Yoke", YokeTab()));
        tabs.TabPages.Add(Page("Rudder", RudderTab()));
        tabs.TabPages.Add(Page("Throttle", ThrottleTab()));
        tabs.TabPages.Add(Page("Mouse buttons", ButtonsTab()));
        tabs.TabPages.Add(Page("Simulator", SimulatorTab()));

        var ok = new Button { Text = "OK", DialogResult = DialogResult.OK, AutoSize = true };
        var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, AutoSize = true };
        ok.Click += OnOk;
        AcceptButton = ok;
        CancelButton = cancel;

        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            FlowDirection = FlowDirection.RightToLeft,
            AutoSize = true,
            Padding = new Padding(8),
        };
        buttons.Controls.Add(cancel);
        buttons.Controls.Add(ok);

        Controls.Add(tabs);
        Controls.Add(buttons);
    }

    /// <summary>The edited settings, valid after the dialog returns OK.</summary>
    public AppSettings Result => _settings;

    private static TabPage Page(string title, Control content)
    {
        var page = new TabPage(title) { UseVisualStyleBackColor = true, AutoScroll = true };
        page.Controls.Add(content);
        return page;
    }

    private Control GeneralTab()
    {
        var grid = Grid();
        var clear = new Button { Text = "Clear", AutoSize = true };
        clear.Click += (_, _) => _activation.Binding = InputBinding.None;
        var activationRow = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = Padding.Empty };
        activationRow.Controls.Add(_activation);
        activationRow.Controls.Add(clear);

        AddRow(grid, "Activation button:", activationRow);
        AddWide(grid, Note("Click the box, then press the key or mouse button to use. A thumb button or the middle button works well."));
        AddRow(grid, "Activation mode:", _mode);
        AddWide(grid, _onlyFocused);
        AddWide(grid, _alignCursor);
        AddWide(grid, _centerOnOff);
        AddWide(grid, _indicator);
        AddWide(grid, _tray);
        AddWide(grid, _startMinimized);
        AddRow(grid, "Updates per second:", _rate);
        return grid;
    }

    private Control YokeTab()
    {
        var grid = Grid();
        AddWide(grid, Note("The cursor position on screen is the yoke position: the middle is neutral, the edges are full travel."));
        AddRow(grid, "Screen area used (%):", _usableArea);
        AddWide(grid, Note("Below 100, full travel is reached before the cursor gets to the edge."));
        AddRow(grid, "Dead zone (%):", _deadzone);
        AddRow(grid, "Response curve:", _curve);
        AddWide(grid, Note("1.0 is linear. Higher values make small movements near the middle gentler."));
        AddWide(grid, _invertPitch);
        AddWide(grid, _invertRoll);
        AddWide(grid, Note("This app has not been tried in every aircraft. If the nose or a wing goes the wrong way, tick the matching invert box."));
        return grid;
    }

    private Control RudderTab()
    {
        var grid = Grid();
        AddWide(grid, _rudderEnabled);
        AddRow(grid, "Rudder button:", _rudderButton);
        AddWide(grid, Note("While the button is held, the yoke stays where it is and moving the mouse sideways moves the rudder. The click does not reach the simulator."));
        AddRow(grid, "Pixels for full rudder:", _rudderDistance);
        AddWide(grid, _rudderReturn);
        AddRow(grid, "Return speed (per second):", _rudderSpeed);
        AddWide(grid, Note("2.0 takes half a second from full deflection back to center."));
        AddWide(grid, _rudderAlign);
        AddWide(grid, _rudderInvert);
        return grid;
    }

    private Control ThrottleTab()
    {
        var grid = Grid();
        AddWide(grid, _throttleEnabled);
        AddRow(grid, "Change per notch (%):", _throttleStep);
        AddWide(grid, _throttleInvert);
        AddWide(grid, _throttleOnlyYoke);
        AddWide(grid, Note("The throttle starts from the lever position the simulator reports, so keyboard or hardware changes are picked up."));
        return grid;
    }

    private Control ButtonsTab()
    {
        _actionList.Columns.Add("Button", 170);
        _actionList.Columns.Add("Event", 220);
        _actionList.Columns.Add("Repeat", 80);
        _actionList.DoubleClick += (_, _) => EditAction();
        RefreshActionList();

        var add = new Button { Text = "Add...", AutoSize = true };
        var edit = new Button { Text = "Edit...", AutoSize = true };
        var remove = new Button { Text = "Remove", AutoSize = true };
        add.Click += (_, _) => AddAction();
        edit.Click += (_, _) => EditAction();
        remove.Click += (_, _) => RemoveAction();
        var row = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = Padding.Empty };
        row.Controls.Add(add);
        row.Controls.Add(edit);
        row.Controls.Add(remove);

        var grid = Grid();
        AddWide(grid, Note("Send a simulator event from a mouse button, for example gear or flaps on the thumb buttons. While mouse yoke is on, the rudder button is used for the rudder instead."));
        AddWide(grid, _actionList);
        AddWide(grid, row);
        AddWide(grid, _actionsOnlyYoke);
        return grid;
    }

    private void RefreshActionList()
    {
        _actionList.BeginUpdate();
        _actionList.Items.Clear();
        foreach (var action in _settings.ButtonActions)
        {
            var item = new ListViewItem(action.Trigger.Describe()) { Tag = action };
            item.SubItems.Add(action.Parameter == 0 ? action.Action : $"{action.Action} ({action.Parameter})");
            item.SubItems.Add(action.RepeatWhileHeld ? "Yes" : "");
            _actionList.Items.Add(item);
        }
        _actionList.EndUpdate();
    }

    private ButtonAction? SelectedAction =>
        _actionList.SelectedItems.Count == 1 ? _actionList.SelectedItems[0].Tag as ButtonAction : null;

    private void AddAction()
    {
        using var dialog = new ButtonActionDialog(new ButtonAction(), _settings.ButtonActions);
        if (dialog.ShowDialog(this) != DialogResult.OK)
            return;
        _settings.ButtonActions.Add(dialog.Result);
        RefreshActionList();
    }

    private void EditAction()
    {
        if (SelectedAction is not { } current)
            return;
        var others = _settings.ButtonActions.Where(a => !ReferenceEquals(a, current)).ToList();
        using var dialog = new ButtonActionDialog(current, others);
        if (dialog.ShowDialog(this) != DialogResult.OK)
            return;
        int index = _settings.ButtonActions.IndexOf(current);
        _settings.ButtonActions[index] = dialog.Result;
        RefreshActionList();
    }

    private void RemoveAction()
    {
        if (SelectedAction is not { } current)
            return;
        _settings.ButtonActions.Remove(current);
        RefreshActionList();
    }

    private Control SimulatorTab()
    {
        var grid = Grid();
        var browse = new Button { Text = "Browse...", AutoSize = true };
        browse.Click += OnBrowse;
        var row = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = Padding.Empty };
        row.Controls.Add(_simConnectPath);
        row.Controls.Add(browse);

        string found = SimConnectLibrary.LoadedFrom ?? SimConnectLibrary.Find() ?? "not found";
        AddRow(grid, "SimConnect.dll:", row);
        AddWide(grid, Note("Leave empty to look next to this app and in the MSFS 2020 and 2024 SDK folders. Changes take effect after a restart."));
        AddWide(grid, Note("In use now: " + found));
        return grid;
    }

    private void OnBrowse(object? sender, EventArgs e)
    {
        using var dialog = new OpenFileDialog
        {
            Title = "Find SimConnect.dll",
            Filter = "SimConnect.dll|SimConnect.dll|All files|*.*",
            CheckFileExists = true,
        };
        if (dialog.ShowDialog(this) == DialogResult.OK)
            _simConnectPath.Text = dialog.FileName;
    }

    private void OnOk(object? sender, EventArgs e)
    {
        var rudderButton = Selected<MouseButton>(_rudderButton);
        var activation = _activation.Binding;
        if (_rudderEnabled.Checked
            && activation is { Kind: BindingKind.Mouse, Modifiers: KeyModifiers.None }
            && activation.Button == rudderButton)
        {
            MessageBox.Show(this, "The activation button and the rudder button are the same. Pick a different one for either.",
                Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            DialogResult = DialogResult.None;
            return;
        }
        if (!activation.IsNone && _settings.ButtonActions.FirstOrDefault(a => a.Trigger == activation) is { } clash)
        {
            MessageBox.Show(this, $"{activation.Describe()} is the activation button and also sends {clash.Action}. Remove one of them on the Mouse buttons tab.",
                Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            DialogResult = DialogResult.None;
            return;
        }

        var s = _settings;
        s.Activation = activation;
        s.ActivationMode = Selected<ActivationMode>(_mode);
        s.OnlyWhenSimFocused = _onlyFocused.Checked;
        s.AlignCursorOnActivate = _alignCursor.Checked;
        s.CenterOnDeactivate = _centerOnOff.Checked;
        s.Indicator = _indicator.Checked ? IndicatorMode.Auto : IndicatorMode.Off;
        s.MinimizeToTray = _tray.Checked;
        s.StartMinimized = _startMinimized.Checked;
        s.UpdateRateHz = (int)_rate.Value;

        s.Yoke.UsableArea = (double)_usableArea.Value / 100;
        s.Yoke.Deadzone = (double)_deadzone.Value / 100;
        s.Yoke.Curve = (double)_curve.Value;
        s.Yoke.InvertPitch = _invertPitch.Checked;
        s.Yoke.InvertRoll = _invertRoll.Checked;

        s.Rudder.Enabled = _rudderEnabled.Checked;
        s.Rudder.Button = rudderButton;
        s.Rudder.DeflectionDistance = (int)_rudderDistance.Value;
        s.Rudder.ReturnToCenter = _rudderReturn.Checked;
        s.Rudder.ReturnSpeed = (double)_rudderSpeed.Value;
        s.Rudder.AlignCursor = _rudderAlign.Checked;
        s.Rudder.Invert = _rudderInvert.Checked;

        s.Throttle.Enabled = _throttleEnabled.Checked;
        s.Throttle.StepPercent = (double)_throttleStep.Value;
        s.Throttle.InvertWheel = _throttleInvert.Checked;
        s.Throttle.OnlyWhileYokeActive = _throttleOnlyYoke.Checked;

        s.ButtonActionsOnlyWhileYokeActive = _actionsOnlyYoke.Checked;
        s.SimConnectPath = _simConnectPath.Text.Trim();
        s.Normalize();
    }
}
