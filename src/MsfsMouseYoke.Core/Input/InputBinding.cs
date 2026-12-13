using System.Text;

namespace MsfsMouseYoke.Core.Input;

[Flags]
public enum KeyModifiers
{
    None = 0,
    Ctrl = 1,
    Shift = 2,
    Alt = 4,
}

public enum BindingKind
{
    None,
    Key,
    Mouse,
}

/// <summary>
/// A key or mouse button, optionally with Ctrl, Shift or Alt held. Stored
/// in the settings file as text, for example "Ctrl+Shift+Y",
/// "MouseMiddle" or "Alt+MouseForward".
/// </summary>
public sealed record InputBinding(BindingKind Kind, int KeyCode, MouseButton Button, KeyModifiers Modifiers)
{
    private const string MousePrefix = "Mouse";

    public static InputBinding None { get; } = new(BindingKind.None, 0, MouseButton.None, KeyModifiers.None);

    public bool IsNone => Kind == BindingKind.None;

    public static InputBinding ForKey(int virtualKey, KeyModifiers modifiers = KeyModifiers.None) =>
        new(BindingKind.Key, virtualKey, MouseButton.None, modifiers);

    public static InputBinding ForMouse(MouseButton button, KeyModifiers modifiers = KeyModifiers.None) =>
        new(BindingKind.Mouse, 0, button, modifiers);

    public bool MatchesKey(int virtualKey, KeyModifiers modifiers) =>
        Kind == BindingKind.Key && KeyCode == virtualKey && Modifiers == modifiers;

    public bool MatchesMouse(MouseButton button, KeyModifiers modifiers) =>
        Kind == BindingKind.Mouse && Button == button && Modifiers == modifiers;

    /// <summary>Text form used in the settings file.</summary>
    public override string ToString()
    {
        if (IsNone)
            return "None";

        var sb = new StringBuilder();
        AppendModifiers(sb, "+");
        sb.Append(Kind == BindingKind.Mouse ? MousePrefix + Button : VirtualKeys.GetName(KeyCode));
        return sb.ToString();
    }

    /// <summary>Text for showing to the user, for example "Ctrl + Mouse forward".</summary>
    public string Describe()
    {
        if (IsNone)
            return "Not set";

        var sb = new StringBuilder();
        AppendModifiers(sb, " + ");
        sb.Append(Kind == BindingKind.Mouse ? DescribeButton(Button) : VirtualKeys.GetName(KeyCode));
        return sb.ToString();
    }

    public static string DescribeButton(MouseButton button) => button switch
    {
        MouseButton.Left => "Left mouse button",
        MouseButton.Right => "Right mouse button",
        MouseButton.Middle => "Middle mouse button",
        MouseButton.Back => "Mouse back (thumb)",
        MouseButton.Forward => "Mouse forward (thumb)",
        _ => "None",
    };

    public static bool TryParse(string? text, out InputBinding binding)
    {
        binding = None;
        if (string.IsNullOrWhiteSpace(text) || text.Trim().Equals("None", StringComparison.OrdinalIgnoreCase))
            return true;

        string[] parts = text.Split('+', StringSplitOptions.TrimEntries);
        var modifiers = KeyModifiers.None;
        for (int i = 0; i < parts.Length - 1; i++)
        {
            KeyModifiers mod = parts[i].ToUpperInvariant() switch
            {
                "CTRL" or "CONTROL" => KeyModifiers.Ctrl,
                "SHIFT" => KeyModifiers.Shift,
                "ALT" => KeyModifiers.Alt,
                _ => KeyModifiers.None,
            };
            if (mod == KeyModifiers.None)
                return false;
            modifiers |= mod;
        }

        string main = parts[^1];
        if (main.Length == 0)
            return false;

        if (main.Length > MousePrefix.Length
            && main.StartsWith(MousePrefix, StringComparison.OrdinalIgnoreCase)
            && char.IsLetter(main[MousePrefix.Length])
            && Enum.TryParse(main.AsSpan(MousePrefix.Length), ignoreCase: true, out MouseButton button)
            && button != MouseButton.None)
        {
            binding = ForMouse(button, modifiers);
            return true;
        }

        if (VirtualKeys.TryGetCode(main, out int vk) && !VirtualKeys.IsModifier(vk))
        {
            binding = ForKey(vk, modifiers);
            return true;
        }

        return false;
    }

    private void AppendModifiers(StringBuilder sb, string separator)
    {
        if (Modifiers.HasFlag(KeyModifiers.Ctrl))
            sb.Append("Ctrl").Append(separator);
        if (Modifiers.HasFlag(KeyModifiers.Shift))
            sb.Append("Shift").Append(separator);
        if (Modifiers.HasFlag(KeyModifiers.Alt))
            sb.Append("Alt").Append(separator);
    }
}
