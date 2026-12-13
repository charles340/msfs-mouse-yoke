namespace MsfsMouseYoke.UI;

/// <summary>A value shown in a combo box under a friendlier name.</summary>
internal sealed record Choice<T>(T Value, string Text)
{
    public override string ToString() => Text;
}

/// <summary>Small helpers for laying out the forms in code.</summary>
internal static class FormLayout
{
    /// <summary>A two-column grid: labels on the left, inputs on the right.</summary>
    public static TableLayoutPanel Grid()
    {
        // Sized to its rows; a filled grid hands the spare height to the last row.
        var grid = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 2,
            Padding = new Padding(10),
        };
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        return grid;
    }

    public static void AddRow(TableLayoutPanel grid, string label, Control input)
    {
        int row = grid.RowCount++;
        grid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        grid.Controls.Add(new Label
        {
            Text = label,
            AutoSize = true,
            Anchor = AnchorStyles.Left,
            Margin = new Padding(0, 6, 12, 6),
        }, 0, row);
        input.Anchor = AnchorStyles.Left;
        grid.Controls.Add(input, 1, row);
    }

    /// <summary>A control that spans both columns, such as a check box or a note.</summary>
    public static void AddWide(TableLayoutPanel grid, Control control)
    {
        int row = grid.RowCount++;
        grid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        control.Margin = new Padding(0, 4, 0, 4);
        grid.Controls.Add(control, 0, row);
        grid.SetColumnSpan(control, 2);
    }

    public static CheckBox Check(string text, bool value) => new() { Text = text, Checked = value, AutoSize = true };

    public static Label Note(string text) => new()
    {
        Text = text,
        AutoSize = true,
        MaximumSize = new Size(440, 0),
        ForeColor = SystemColors.GrayText,
    };

    public static NumericUpDown Number(decimal min, decimal max, decimal value, int decimals = 0, decimal step = 1) => new()
    {
        Minimum = min,
        Maximum = max,
        DecimalPlaces = decimals,
        Increment = step,
        Value = Math.Clamp(value, min, max),
        Width = 90,
    };

    public static ComboBox Combo<T>(IEnumerable<Choice<T>> choices, T selected)
    {
        var combo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 240 };
        foreach (var choice in choices)
        {
            combo.Items.Add(choice);
            if (EqualityComparer<T>.Default.Equals(choice.Value, selected))
                combo.SelectedItem = choice;
        }
        if (combo.SelectedIndex < 0 && combo.Items.Count > 0)
            combo.SelectedIndex = 0;
        return combo;
    }

    public static T Selected<T>(ComboBox combo) => ((Choice<T>)combo.SelectedItem!).Value;
}
