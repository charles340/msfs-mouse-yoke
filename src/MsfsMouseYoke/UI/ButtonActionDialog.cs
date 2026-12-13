using MsfsMouseYoke.Core.Input;
using MsfsMouseYoke.Core.Settings;
using static MsfsMouseYoke.UI.FormLayout;

namespace MsfsMouseYoke.UI;

/// <summary>Edits one mouse button action.</summary>
internal sealed class ButtonActionDialog : Form
{
    private readonly IReadOnlyList<ButtonAction> _others;
    private readonly BindingBox _trigger = new() { AllowKeys = false, Width = 240 };
    private readonly ComboBox _action = new() { DropDownStyle = ComboBoxStyle.DropDown, Width = 300 };
    private readonly Label _description = Note("");
    private readonly NumericUpDown _parameter = Number(0, uint.MaxValue, 0);
    private readonly CheckBox _repeat = Check("Repeat while held", false);

    public ButtonActionDialog(ButtonAction action, IReadOnlyList<ButtonAction> others)
    {
        _others = others;

        Text = "Mouse button action";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        Font = SystemFonts.MessageBoxFont ?? Font;

        foreach (var info in SimEventCatalog.Common)
            _action.Items.Add(info.Name);
        _action.AutoCompleteMode = AutoCompleteMode.SuggestAppend;
        _action.AutoCompleteSource = AutoCompleteSource.ListItems;
        _action.TextChanged += (_, _) => UpdateDescription();

        _trigger.Binding = action.Trigger;
        _action.Text = action.Action;
        _parameter.Width = 120;
        _parameter.Value = action.Parameter;
        _repeat.Checked = action.RepeatWhileHeld;

        var grid = Grid();
        AddRow(grid, "Mouse button:", _trigger);
        AddWide(grid, Note("Click the box, then press the button. Ctrl, Shift and Alt can be held as well."));
        AddRow(grid, "Simulator event:", _action);
        AddWide(grid, _description);
        AddRow(grid, "Event data:", _parameter);
        AddWide(grid, Note("Most events ignore this. A few, such as FLAPS_SET, read a value from it."));
        AddWide(grid, _repeat);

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

        Controls.Add(grid);
        Controls.Add(buttons);
        UpdateDescription();
    }

    public ButtonAction Result { get; private set; } = new();

    private void UpdateDescription()
    {
        string name = _action.Text.Trim();
        _description.Text = SimEventCatalog.Describe(name)
            ?? (SimEventCatalog.IsValidAction(name) ? "Sent to the simulator as typed." : "Pick an event from the list or type a SimConnect event name.");
    }

    private void OnOk(object? sender, EventArgs e)
    {
        string name = _action.Text.Trim();
        string? problem = null;

        if (_trigger.Binding.Kind != BindingKind.Mouse)
            problem = "Press the mouse button this action should use.";
        else if (!SimEventCatalog.IsValidAction(name))
            problem = $"\"{name}\" is not a valid event name. Event names look like GEAR_TOGGLE.";
        else if (_others.Any(o => o.Trigger == _trigger.Binding))
            problem = _trigger.Binding.Describe() + " already has an action.";

        if (problem is not null)
        {
            MessageBox.Show(this, problem, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            DialogResult = DialogResult.None;
            return;
        }

        // Simulator event names are upper case; app actions keep their own spelling.
        if (!AppActions.IsAppAction(name))
            name = name.ToUpperInvariant();

        Result = new ButtonAction
        {
            Trigger = _trigger.Binding,
            Action = name,
            Parameter = (uint)_parameter.Value,
            RepeatWhileHeld = _repeat.Checked,
        };
    }
}
