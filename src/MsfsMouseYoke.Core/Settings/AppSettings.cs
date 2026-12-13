using System.Text.Json.Serialization;
using MsfsMouseYoke.Core.Input;

namespace MsfsMouseYoke.Core.Settings;

public enum ActivationMode
{
    /// <summary>Press once to turn mouse yoke on, press again to turn it off.</summary>
    Toggle,

    /// <summary>Mouse yoke is on only while the button is held.</summary>
    Hold,
}

public sealed class AppSettings
{
    public const int CurrentVersion = 1;

    public int Version { get; set; } = CurrentVersion;

    /// <summary>The key or mouse button that turns mouse yoke on and off.</summary>
    public InputBinding Activation { get; set; } = InputBinding.None;

    public ActivationMode ActivationMode { get; set; } = ActivationMode.Toggle;

    /// <summary>Ignore input unless MSFS 2020 or 2024 is the foreground window.</summary>
    public bool OnlyWhenSimFocused { get; set; } = true;

    /// <summary>
    /// When mouse yoke is switched on, move the cursor to where the yoke was
    /// left so the controls do not jump.
    /// </summary>
    public bool AlignCursorOnActivate { get; set; } = true;

    /// <summary>Center the yoke and rudder when mouse yoke is switched off.</summary>
    public bool CenterOnDeactivate { get; set; }

    /// <summary>How often the controls are sent to the simulator, 20 to 120 per second.</summary>
    public int UpdateRateHz { get; set; } = 60;

    /// <summary>Draw the on-screen indicator while mouse yoke is on.</summary>
    public bool ShowIndicator { get; set; } = true;

    public bool MinimizeToTray { get; set; } = true;

    public bool StartMinimized { get; set; }

    /// <summary>
    /// Full path to SimConnect.dll, or a folder holding it. Leave empty to
    /// search next to the app and in the MSFS SDK folders.
    /// </summary>
    public string? SimConnectPath { get; set; }

    public YokeSettings Yoke { get; set; } = new();

    public RudderSettings Rudder { get; set; } = new();

    public ThrottleSettings Throttle { get; set; } = new();

    /// <summary>Mouse buttons that send simulator events.</summary>
    public List<ButtonAction> ButtonActions { get; set; } = new();

    /// <summary>Only run button actions while mouse yoke is on.</summary>
    public bool ButtonActionsOnlyWhileYokeActive { get; set; }

    [JsonIgnore]
    public bool NeedsSetup => Activation.IsNone;

    /// <summary>Fills in missing sections and pulls values back into range.</summary>
    public void Normalize()
    {
        Activation ??= InputBinding.None;
        Yoke ??= new YokeSettings();
        Rudder ??= new RudderSettings();
        Throttle ??= new ThrottleSettings();
        ButtonActions ??= new List<ButtonAction>();
        ButtonActions.RemoveAll(a => a is null);
        foreach (var action in ButtonActions)
        {
            action.Trigger ??= InputBinding.None;
            action.Action = action.Action?.Trim() ?? "";
        }

        UpdateRateHz = Math.Clamp(UpdateRateHz, 20, 120);
        if (!Enum.IsDefined(ActivationMode))
            ActivationMode = ActivationMode.Toggle;
        if (string.IsNullOrWhiteSpace(SimConnectPath))
            SimConnectPath = null;

        Yoke.Normalize();
        Rudder.Normalize();
        Throttle.Normalize();
        Version = CurrentVersion;
    }

    public AppSettings Clone() => SettingsStore.Deserialize(SettingsStore.Serialize(this));
}
