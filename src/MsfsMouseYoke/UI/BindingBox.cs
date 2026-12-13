using MsfsMouseYoke.Core.Input;

namespace MsfsMouseYoke.UI;

/// <summary>
/// A box that records the next key combination or mouse button pressed
/// while it has focus. The left button is never recorded, because it is
/// the click that puts focus in the box.
/// </summary>
internal sealed class BindingBox : TextBox
{
    private const int WM_CONTEXTMENU = 0x007B;

    private InputBinding _binding = InputBinding.None;

    public BindingBox()
    {
        ReadOnly = true;
        BackColor = SystemColors.Window;
        Cursor = Cursors.Hand;
        ShortcutsEnabled = false;
        UpdateText();
    }

    public event EventHandler? BindingChanged;

    /// <summary>Accept keyboard keys. When false, only mouse buttons are recorded.</summary>
    public bool AllowKeys { get; set; } = true;

    public bool AllowRightButton { get; set; } = true;

    public InputBinding Binding
    {
        get => _binding;
        set
        {
            _binding = value ?? InputBinding.None;
            UpdateText();
        }
    }

    protected override void OnGotFocus(EventArgs e)
    {
        base.OnGotFocus(e);
        Text = AllowKeys ? "Press a key or mouse button..." : "Press a mouse button...";
        SelectionLength = 0;
    }

    protected override void OnLostFocus(EventArgs e)
    {
        base.OnLostFocus(e);
        UpdateText();
    }

    protected override bool IsInputKey(Keys keyData)
    {
        // Let Tab move between fields; take every other key.
        return (keyData & Keys.KeyCode) != Keys.Tab || base.IsInputKey(keyData);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        e.SuppressKeyPress = true;
        e.Handled = true;

        if (e.KeyCode == Keys.Escape && e.Modifiers == Keys.None)
        {
            Parent?.SelectNextControl(this, true, true, true, true);
            return;
        }
        if (!AllowKeys || IsModifierKey(e.KeyCode))
            return;

        Commit(InputBinding.ForKey((int)e.KeyCode, ToModifiers(e.Modifiers)));
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (!Focused)
            return;

        MouseButton button = e.Button switch
        {
            MouseButtons.Middle => MouseButton.Middle,
            MouseButtons.XButton1 => MouseButton.Back,
            MouseButtons.XButton2 => MouseButton.Forward,
            MouseButtons.Right when AllowRightButton => MouseButton.Right,
            _ => MouseButton.None,
        };
        if (button != MouseButton.None)
            Commit(InputBinding.ForMouse(button, ToModifiers(ModifierKeys)));
    }

    protected override void WndProc(ref Message m)
    {
        // Right-click is a binding here, not a request for the edit menu.
        if (m.Msg == WM_CONTEXTMENU)
            return;
        base.WndProc(ref m);
    }

    private void Commit(InputBinding binding)
    {
        _binding = binding;
        BindingChanged?.Invoke(this, EventArgs.Empty);
        // Move on so the next press is not recorded too.
        Parent?.SelectNextControl(this, true, true, true, true);
        UpdateText();
    }

    private void UpdateText() => Text = _binding.Describe();

    private static bool IsModifierKey(Keys key) =>
        key is Keys.ShiftKey or Keys.ControlKey or Keys.Menu or Keys.LShiftKey or Keys.RShiftKey
            or Keys.LControlKey or Keys.RControlKey or Keys.LMenu or Keys.RMenu or Keys.LWin or Keys.RWin;

    private static KeyModifiers ToModifiers(Keys modifiers)
    {
        var mods = KeyModifiers.None;
        if (modifiers.HasFlag(Keys.Control))
            mods |= KeyModifiers.Ctrl;
        if (modifiers.HasFlag(Keys.Shift))
            mods |= KeyModifiers.Shift;
        if (modifiers.HasFlag(Keys.Alt))
            mods |= KeyModifiers.Alt;
        return mods;
    }
}
