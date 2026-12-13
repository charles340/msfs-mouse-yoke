using System.Collections.ObjectModel;
using System.Globalization;
using MsfsMouseYoke.Core.Input;
using MsfsMouseYoke.Core.Settings;

namespace MsfsMouseYoke.UI.ViewModels;

/// <summary>Settings for the window to bind to. Setters apply and save at once.</summary>
public sealed class SettingsViewModel : ObservableObject
{
    private readonly SettingsSession _session;

    internal SettingsViewModel(SettingsSession session)
    {
        _session = session;
        _session.Changed += (_, _) =>
        {
            RebuildActions();
            // Every value may have changed (reset, a page editing the list), so refresh all of them.
            OnPropertyChanged(string.Empty);
        };
        RebuildActions();
    }

    private AppSettings S => _session.Current;

    // Choices for drop-down lists.

    public IReadOnlyList<Choice<ActivationMode>> ActivationModes { get; } =
    [
        new(ActivationMode.Toggle, "Press to switch on, press again to switch off"),
        new(ActivationMode.Hold, "On only while held down"),
    ];

    public IReadOnlyList<Choice<MouseMode>> MouseModes { get; } =
    [
        new(MouseMode.Relative, "Relative: moving the mouse moves the yoke"),
        new(MouseMode.Absolute, "Absolute: cursor position is the yoke position"),
    ];

    public IReadOnlyList<Choice<IndicatorMode>> IndicatorModes { get; } =
    [
        new(IndicatorMode.Auto, "Automatic, hidden in full screen"),
        new(IndicatorMode.Always, "Always"),
        new(IndicatorMode.Off, "Off"),
    ];

    public IReadOnlyList<Choice<MouseButton>> RudderButtons { get; } =
        new[] { MouseButton.Left, MouseButton.Right, MouseButton.Middle, MouseButton.Back, MouseButton.Forward }
            .Select(b => new Choice<MouseButton>(b, InputBinding.DescribeButton(b)))
            .ToList();

    // Activation

    public InputBinding Activation
    {
        get => S.Activation;
        set
        {
            bool first = S.NeedsSetup && !value.IsNone;
            Change(s => s.Activation = value);
            if (first)
                AppLog.Write($"Ready. In the simulator, press {Phrases.Binding(value)} to fly with the mouse.");
        }
    }

    public bool NeedsSetup => S.NeedsSetup;

    public ActivationMode ActivationMode
    {
        get => S.ActivationMode;
        set => Change(s => s.ActivationMode = value);
    }

    public bool OnlyWhenSimFocused
    {
        get => S.OnlyWhenSimFocused;
        set => Change(s => s.OnlyWhenSimFocused = value);
    }

    /// <summary>A problem with the chosen buttons, or empty.</summary>
    public string ActivationWarning
    {
        get
        {
            var activation = S.Activation;
            if (S.Rudder.Enabled && activation is { Kind: BindingKind.Mouse, Modifiers: KeyModifiers.None }
                && activation.Button == S.Rudder.Button)
            {
                return "The activation button is also the rudder button, so the rudder cannot be used. Pick a different rudder button.";
            }
            if (!activation.IsNone && S.ButtonActions.FirstOrDefault(a => a.Trigger == activation) is { } clash)
                return $"{activation.Describe()} is the activation button and also sends {clash.Action}. The activation wins.";
            return "";
        }
    }

    // Yoke

    public MouseMode MouseMode
    {
        get => S.MouseMode;
        set => Change(s => s.MouseMode = value);
    }

    public bool IsRelative => S.MouseMode == MouseMode.Relative;

    public bool IsAbsolute => S.MouseMode == MouseMode.Absolute;

    public double MouseTravel
    {
        get => S.Yoke.MouseTravel;
        set => Change(s => s.Yoke.MouseTravel = (int)Math.Round(value));
    }

    public string MouseTravelText => $"{S.Yoke.MouseTravel} px";

    public double UsableAreaPercent
    {
        get => S.Yoke.UsableArea * 100;
        set => Change(s => s.Yoke.UsableArea = Math.Round(value) / 100);
    }

    public string UsableAreaText => Percent(S.Yoke.UsableArea * 100);

    public bool AlignCursorOnActivate
    {
        get => S.AlignCursorOnActivate;
        set => Change(s => s.AlignCursorOnActivate = value);
    }

    public double DeadzonePercent
    {
        get => S.Yoke.Deadzone * 100;
        set => Change(s => s.Yoke.Deadzone = Math.Round(value) / 100);
    }

    public string DeadzoneText => Percent(S.Yoke.Deadzone * 100);

    public double Curve
    {
        get => S.Yoke.Curve;
        set => Change(s => s.Yoke.Curve = Math.Round(value, 1));
    }

    public string CurveText => S.Yoke.Curve.ToString("0.0", CultureInfo.InvariantCulture);

    public bool InvertPitch
    {
        get => S.Yoke.InvertPitch;
        set => Change(s => s.Yoke.InvertPitch = value);
    }

    public bool InvertRoll
    {
        get => S.Yoke.InvertRoll;
        set => Change(s => s.Yoke.InvertRoll = value);
    }

    public bool CenterOnDeactivate
    {
        get => S.CenterOnDeactivate;
        set => Change(s => s.CenterOnDeactivate = value);
    }

    // Rudder

    public bool RudderEnabled
    {
        get => S.Rudder.Enabled;
        set => Change(s => s.Rudder.Enabled = value);
    }

    public string RudderSummary =>
        $"Hold {Phrases.Button(S.Rudder.Button)} and move the mouse sideways to steer the rudder.";

    public MouseButton RudderButton
    {
        get => S.Rudder.Button;
        set => Change(s => s.Rudder.Button = value);
    }

    public double RudderDistance
    {
        get => S.Rudder.DeflectionDistance;
        set => Change(s => s.Rudder.DeflectionDistance = (int)Math.Round(value));
    }

    public string RudderDistanceText => $"{S.Rudder.DeflectionDistance} px";

    public bool RudderReturn
    {
        get => S.Rudder.ReturnToCenter;
        set => Change(s => s.Rudder.ReturnToCenter = value);
    }

    /// <summary>
    /// Seconds from full rudder back to center. The file stores a speed,
    /// but a time is easier to picture.
    /// </summary>
    public double RudderReturnTime
    {
        get => Math.Round(1.0 / S.Rudder.ReturnSpeed, 1);
        set => Change(s => s.Rudder.ReturnSpeed = 1.0 / Math.Max(0.1, Math.Round(value, 1)));
    }

    public string RudderReturnTimeText =>
        string.Create(CultureInfo.InvariantCulture, $"{RudderReturnTime:0.0} s");

    public bool RudderAlign
    {
        get => S.Rudder.AlignCursor;
        set => Change(s => s.Rudder.AlignCursor = value);
    }

    public bool RudderInvert
    {
        get => S.Rudder.Invert;
        set => Change(s => s.Rudder.Invert = value);
    }

    // Throttle

    public bool ThrottleEnabled
    {
        get => S.Throttle.Enabled;
        set => Change(s => s.Throttle.Enabled = value);
    }

    public double ThrottleStep
    {
        get => S.Throttle.StepPercent;
        set => Change(s => s.Throttle.StepPercent = Math.Round(value * 2) / 2);
    }

    public string ThrottleStepText => Percent(S.Throttle.StepPercent, "0.#");

    public bool ThrottleInvert
    {
        get => S.Throttle.InvertWheel;
        set => Change(s => s.Throttle.InvertWheel = value);
    }

    public bool ThrottleOnlyWhileYokeActive
    {
        get => S.Throttle.OnlyWhileYokeActive;
        set => Change(s => s.Throttle.OnlyWhileYokeActive = value);
    }

    // Feedback and app

    public IndicatorMode Indicator
    {
        get => S.Indicator;
        set => Change(s => s.Indicator = value);
    }

    public bool SoundCues
    {
        get => S.SoundCues;
        set => Change(s => s.SoundCues = value);
    }

    public bool MinimizeToTray
    {
        get => S.MinimizeToTray;
        set => Change(s => s.MinimizeToTray = value);
    }

    public bool StartMinimized
    {
        get => S.StartMinimized;
        set => Change(s => s.StartMinimized = value);
    }

    public double UpdateRate
    {
        get => S.UpdateRateHz;
        set => Change(s => s.UpdateRateHz = (int)Math.Round(value));
    }

    public string UpdateRateText => $"{S.UpdateRateHz} per second";

    public string? SimConnectPath
    {
        get => S.SimConnectPath;
        set => Change(s => s.SimConnectPath = value);
    }

    public bool HasCustomSimConnect => S.SimConnectPath is not null;

    // Mouse buttons

    public ObservableCollection<ButtonActionItem> ButtonActions { get; } = new();

    public bool HasButtonActions => S.ButtonActions.Count > 0;

    public bool ButtonActionsOnlyWhileYokeActive
    {
        get => S.ButtonActionsOnlyWhileYokeActive;
        set => Change(s => s.ButtonActionsOnlyWhileYokeActive = value);
    }

    internal AppSettings Current => S;

    internal void SaveAction(ButtonAction? replacing, ButtonAction action) => _session.Edit(s =>
    {
        int index = replacing is null ? -1 : s.ButtonActions.IndexOf(replacing);
        if (index >= 0)
            s.ButtonActions[index] = action;
        else
            s.ButtonActions.Add(action);
    });

    internal void RemoveAction(ButtonAction action) => _session.Edit(s => s.ButtonActions.Remove(action));

    /// <summary>Puts every setting back to its default but keeps the activation button.</summary>
    internal void ResetToDefaults()
    {
        var fresh = new AppSettings { Activation = S.Activation };
        fresh.Normalize();
        _session.Replace(fresh);
    }

    private void Change(Action<AppSettings> change) => _session.Edit(change);

    private void RebuildActions()
    {
        ButtonActions.Clear();
        foreach (var action in S.ButtonActions)
            ButtonActions.Add(new ButtonActionItem(action));
    }

    private static string Percent(double value, string format = "0") =>
        value.ToString(format, CultureInfo.InvariantCulture) + " %";
}

/// <summary>A mouse button action as shown in the list.</summary>
public sealed class ButtonActionItem
{
    internal ButtonActionItem(ButtonAction action)
    {
        Action = action;
    }

    internal ButtonAction Action { get; }

    public string Trigger => Action.Trigger.Describe();

    public string Title => SimEventCatalog.Describe(Action.Action) ?? Action.Action;

    public string Detail
    {
        get
        {
            string text = AppActions.IsAppAction(Action.Action) ? "Handled by this app" : Action.Action;
            if (Action.Parameter != 0)
                text += $", value {Action.Parameter}";
            if (Action.RepeatWhileHeld)
                text += ", repeats while held";
            return text;
        }
    }
}

/// <summary>Bits of text used in more than one place.</summary>
internal static class Phrases
{
    public static string Button(MouseButton button) => button switch
    {
        MouseButton.Left => "the left mouse button",
        MouseButton.Right => "the right mouse button",
        MouseButton.Middle => "the middle mouse button",
        MouseButton.Back => "the back thumb button",
        MouseButton.Forward => "the forward thumb button",
        _ => "the rudder button",
    };

    public static string Binding(InputBinding binding) =>
        binding is { Kind: BindingKind.Mouse, Modifiers: KeyModifiers.None } ? Button(binding.Button) : binding.Describe();
}
