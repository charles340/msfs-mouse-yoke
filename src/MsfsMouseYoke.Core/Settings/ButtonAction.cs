using MsfsMouseYoke.Core.Input;

namespace MsfsMouseYoke.Core.Settings;

/// <summary>
/// A mouse button (with optional Ctrl, Shift or Alt) that sends a
/// simulator event, in the spirit of the MouseButtons X-Plane plugin.
/// </summary>
public sealed class ButtonAction
{
    public InputBinding Trigger { get; set; } = InputBinding.None;

    /// <summary>
    /// A SimConnect event name such as "GEAR_TOGGLE", or one of the
    /// <see cref="AppActions"/> names.
    /// </summary>
    public string Action { get; set; } = "";

    /// <summary>Data sent with the event. Most events ignore it.</summary>
    public uint Parameter { get; set; }

    /// <summary>Keep sending the event while the button is held, for events like BRAKES.</summary>
    public bool RepeatWhileHeld { get; set; }

    public bool IsValid =>
        Trigger is { Kind: BindingKind.Mouse } && SimEventCatalog.IsValidAction(Action);
}

/// <summary>Actions handled by this app instead of the simulator.</summary>
public static class AppActions
{
    public const string Prefix = "app:";
    public const string ToggleYoke = "app:toggle-yoke";
    public const string CenterControls = "app:center-controls";

    public static bool IsAppAction(string action) =>
        action.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase);

    public static bool IsKnown(string action) =>
        action.Equals(ToggleYoke, StringComparison.OrdinalIgnoreCase)
        || action.Equals(CenterControls, StringComparison.OrdinalIgnoreCase);
}
