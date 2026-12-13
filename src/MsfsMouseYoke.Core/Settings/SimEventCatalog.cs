using System.Text.RegularExpressions;

namespace MsfsMouseYoke.Core.Settings;

public sealed record SimEventInfo(string Name, string Description)
{
    public override string ToString() => $"{Name}  ({Description})";
}

/// <summary>
/// Events offered in the button action list. Any other SimConnect event
/// name can be typed in by hand.
/// </summary>
public static partial class SimEventCatalog
{
    public static IReadOnlyList<SimEventInfo> Common { get; } =
    [
        new(AppActions.ToggleYoke, "Turn mouse yoke on or off"),
        new(AppActions.CenterControls, "Center the yoke and rudder"),
        new("GEAR_TOGGLE", "Landing gear up or down"),
        new("FLAPS_INCR", "Flaps down one notch"),
        new("FLAPS_DECR", "Flaps up one notch"),
        new("FLAPS_UP", "Flaps fully up"),
        new("FLAPS_DOWN", "Flaps fully down"),
        new("SPOILERS_TOGGLE", "Spoilers in or out"),
        new("SPOILERS_ARM_TOGGLE", "Arm or disarm spoilers"),
        new("BRAKES", "Wheel brakes, use with repeat while held"),
        new("PARKING_BRAKES", "Parking brake on or off"),
        new("ELEV_TRIM_UP", "Elevator trim nose up"),
        new("ELEV_TRIM_DN", "Elevator trim nose down"),
        new("AP_MASTER", "Autopilot master on or off"),
        new("AUTOPILOT_OFF", "Autopilot off"),
        new("THROTTLE_CUT", "Throttle to idle"),
        new("THROTTLE_FULL", "Throttle to full"),
        new("THROTTLE_INCR", "Throttle up a little"),
        new("THROTTLE_DECR", "Throttle down a little"),
        new("LANDING_LIGHTS_TOGGLE", "Landing lights"),
        new("STROBES_TOGGLE", "Strobe lights"),
        new("TOGGLE_BEACON_LIGHTS", "Beacon light"),
        new("TOGGLE_NAV_LIGHTS", "Navigation lights"),
        new("TOGGLE_TAXI_LIGHTS", "Taxi lights"),
        new("TOGGLE_PUSHBACK", "Start or stop pushback"),
        new("TOGGLE_MASTER_BATTERY", "Battery master"),
        new("PAUSE_TOGGLE", "Pause the simulator"),
        new("SMOKE_TOGGLE", "Smoke system"),
    ];

    /// <summary>
    /// SimConnect event names are letters, digits and underscores. Some
    /// add-on aircraft use dotted names like "A32NX.FCU_AP_1_PUSH".
    /// </summary>
    public static bool IsValidEventName(string? name) =>
        !string.IsNullOrWhiteSpace(name) && EventNamePattern().IsMatch(name);

    public static bool IsValidAction(string? action) =>
        action is not null && (AppActions.IsKnown(action) || IsValidEventName(action));

    public static string? Describe(string action) =>
        Common.FirstOrDefault(e => e.Name.Equals(action, StringComparison.OrdinalIgnoreCase))?.Description;

    [GeneratedRegex(@"^[A-Za-z][A-Za-z0-9_]*(\.[A-Za-z0-9_]+)*$")]
    private static partial Regex EventNamePattern();
}
