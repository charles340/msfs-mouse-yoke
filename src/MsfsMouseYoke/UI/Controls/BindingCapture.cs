using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using MsfsMouseYoke.Core.Input;
using InputBinding = MsfsMouseYoke.Core.Input.InputBinding;

namespace MsfsMouseYoke.UI.Controls;

/// <summary>
/// Shows a key or mouse button. Click it, then press the key or button to
/// use; Esc cancels. The left button is never recorded because it is
/// needed for clicking.
/// </summary>
public sealed class BindingCapture : Button
{
    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
        nameof(Value), typeof(InputBinding), typeof(BindingCapture),
        new FrameworkPropertyMetadata(InputBinding.None, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
            (d, _) => ((BindingCapture)d).ShowValue()));

    public static readonly DependencyProperty AllowKeysProperty = DependencyProperty.Register(
        nameof(AllowKeys), typeof(bool), typeof(BindingCapture), new PropertyMetadata(true));

    private static readonly DependencyPropertyKey IsCapturingKey = DependencyProperty.RegisterReadOnly(
        nameof(IsCapturing), typeof(bool), typeof(BindingCapture), new PropertyMetadata(false));

    public static readonly DependencyProperty IsCapturingProperty = IsCapturingKey.DependencyProperty;

    public BindingCapture()
    {
        ShowValue();
    }

    /// <summary>
    /// Raised with true when any capture field starts listening and false
    /// when it stops, so the app can stop acting on the press meanwhile.
    /// </summary>
    public static event Action<bool>? CaptureChanged;

    public InputBinding Value
    {
        get => (InputBinding)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    /// <summary>False to accept mouse buttons only.</summary>
    public bool AllowKeys
    {
        get => (bool)GetValue(AllowKeysProperty);
        set => SetValue(AllowKeysProperty, value);
    }

    public bool IsCapturing => (bool)GetValue(IsCapturingProperty);

    protected override void OnClick()
    {
        base.OnClick();
        if (!IsCapturing)
            BeginCapture();
    }

    protected override void OnPreviewMouseDown(MouseButtonEventArgs e)
    {
        if (!IsCapturing)
        {
            base.OnPreviewMouseDown(e);
            return;
        }

        e.Handled = true;
        var button = e.ChangedButton switch
        {
            System.Windows.Input.MouseButton.Right => Core.Input.MouseButton.Right,
            System.Windows.Input.MouseButton.Middle => Core.Input.MouseButton.Middle,
            System.Windows.Input.MouseButton.XButton1 => Core.Input.MouseButton.Back,
            System.Windows.Input.MouseButton.XButton2 => Core.Input.MouseButton.Forward,
            _ => Core.Input.MouseButton.None,
        };
        if (button != Core.Input.MouseButton.None)
        {
            EndCapture(InputBinding.ForMouse(button, CurrentModifiers()));
            return;
        }

        // A left click somewhere else cancels; one on the field is ignored.
        var p = e.GetPosition(this);
        if (p.X < 0 || p.Y < 0 || p.X > ActualWidth || p.Y > ActualHeight)
            EndCapture(null);
    }

    protected override void OnPreviewMouseUp(MouseButtonEventArgs e)
    {
        // The release of the recorded button must not count as a click.
        if (IsCapturing || e.ChangedButton != System.Windows.Input.MouseButton.Left)
            e.Handled = true;
        base.OnPreviewMouseUp(e);
    }

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        if (!IsCapturing)
        {
            base.OnPreviewKeyDown(e);
            return;
        }

        e.Handled = true;
        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        if (key == Key.Escape)
        {
            EndCapture(null);
            return;
        }

        int vk = KeyInterop.VirtualKeyFromKey(key);
        if (!AllowKeys || vk == 0 || VirtualKeys.IsModifier(vk))
            return;
        EndCapture(InputBinding.ForKey(vk, CurrentModifiers()));
    }

    protected override void OnLostMouseCapture(MouseEventArgs e)
    {
        base.OnLostMouseCapture(e);
        if (IsCapturing && !IsMouseCaptured)
            EndCapture(null);
    }

    protected override void OnLostKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
        base.OnLostKeyboardFocus(e);
        if (IsCapturing)
            EndCapture(null);
    }

    private void BeginCapture()
    {
        SetValue(IsCapturingKey, true);
        Content = AllowKeys ? "Press a key or mouse button..." : "Press a mouse button...";
        Focus();
        // Clicks anywhere in the window come here while listening.
        CaptureMouse();
        CaptureChanged?.Invoke(true);
    }

    private void EndCapture(InputBinding? result)
    {
        if (!IsCapturing)
            return;
        SetValue(IsCapturingKey, false);
        if (IsMouseCaptured)
            ReleaseMouseCapture();
        if (result is not null)
            Value = result;
        ShowValue();
        CaptureChanged?.Invoke(false);
    }

    private void ShowValue()
    {
        if (!IsCapturing)
            Content = Value.IsNone ? "Click to choose" : Value.Describe();
    }

    private static KeyModifiers CurrentModifiers()
    {
        var mods = KeyModifiers.None;
        var held = Keyboard.Modifiers;
        if (held.HasFlag(ModifierKeys.Control))
            mods |= KeyModifiers.Ctrl;
        if (held.HasFlag(ModifierKeys.Shift))
            mods |= KeyModifiers.Shift;
        if (held.HasFlag(ModifierKeys.Alt))
            mods |= KeyModifiers.Alt;
        return mods;
    }
}
