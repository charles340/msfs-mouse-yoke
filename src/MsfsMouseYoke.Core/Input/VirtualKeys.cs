using System.Globalization;

namespace MsfsMouseYoke.Core.Input;

/// <summary>Names for Windows virtual key codes, used in the settings file and the UI.</summary>
public static class VirtualKeys
{
    public const int Shift = 0x10;
    public const int Control = 0x11;
    public const int Alt = 0x12;

    private static readonly Dictionary<int, string> Names = BuildNames();
    private static readonly Dictionary<string, int> Codes =
        Names.ToDictionary(p => p.Value, p => p.Key, StringComparer.OrdinalIgnoreCase);

    /// <summary>Shift, Ctrl, Alt (either side) and the Windows keys.</summary>
    public static bool IsModifier(int vk) =>
        vk is Shift or Control or Alt or 0x5B or 0x5C || (vk >= 0xA0 && vk <= 0xA5);

    public static string GetName(int vk) =>
        Names.TryGetValue(vk, out var name) ? name : "0x" + vk.ToString("X2", CultureInfo.InvariantCulture);

    public static bool TryGetCode(string name, out int vk)
    {
        if (Codes.TryGetValue(name, out vk))
            return true;

        if (name.StartsWith("0x", StringComparison.OrdinalIgnoreCase)
            && int.TryParse(name.AsSpan(2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out vk)
            && vk is > 0 and < 0xFF)
        {
            return true;
        }

        vk = 0;
        return false;
    }

    private static Dictionary<int, string> BuildNames()
    {
        var names = new Dictionary<int, string>();

        for (char c = 'A'; c <= 'Z'; c++)
            names[c] = c.ToString();
        for (int i = 0; i <= 9; i++)
        {
            names[0x30 + i] = i.ToString(CultureInfo.InvariantCulture);
            names[0x60 + i] = "NumPad" + i.ToString(CultureInfo.InvariantCulture);
        }
        for (int i = 1; i <= 24; i++)
            names[0x6F + i] = "F" + i.ToString(CultureInfo.InvariantCulture);

        names[0x08] = "Backspace";
        names[0x09] = "Tab";
        names[0x0D] = "Enter";
        names[0x13] = "Pause";
        names[0x14] = "CapsLock";
        names[0x1B] = "Escape";
        names[0x20] = "Space";
        names[0x21] = "PageUp";
        names[0x22] = "PageDown";
        names[0x23] = "End";
        names[0x24] = "Home";
        names[0x25] = "Left";
        names[0x26] = "Up";
        names[0x27] = "Right";
        names[0x28] = "Down";
        names[0x2C] = "PrintScreen";
        names[0x2D] = "Insert";
        names[0x2E] = "Delete";
        names[0x6A] = "Multiply";
        names[0x6B] = "Add";
        names[0x6D] = "Subtract";
        names[0x6E] = "Decimal";
        names[0x6F] = "Divide";
        names[0x90] = "NumLock";
        names[0x91] = "ScrollLock";
        names[0xBA] = "Semicolon";
        names[0xBB] = "Equals";
        names[0xBC] = "Comma";
        names[0xBD] = "Minus";
        names[0xBE] = "Period";
        names[0xBF] = "Slash";
        names[0xC0] = "Backtick";
        names[0xDB] = "LeftBracket";
        names[0xDC] = "Backslash";
        names[0xDD] = "RightBracket";
        names[0xDE] = "Quote";
        return names;
    }
}
