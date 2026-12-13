using MsfsMouseYoke.Core.Control;
using MsfsMouseYoke.Core.Settings;

namespace MsfsMouseYoke.Core.Input;

/// <summary>
/// Decides what each mouse button, wheel and key event does. Every
/// handler returns true when the event was used and should be kept away
/// from the simulator, so that holding the rudder button does not also
/// click a switch in the cockpit.
/// </summary>
public sealed class InputRouter
{
    public const int EscapeKey = 0x1B;

    private readonly FlightController _flight;
    private readonly ButtonActionRunner _actions;
    private readonly Func<bool> _isSimFocused;
    private readonly HashSet<MouseButton> _swallowed = new();
    private readonly Dictionary<MouseButton, ButtonAction> _heldActions = new();
    private AppSettings _settings;
    private bool _activationKeyDown;
    private bool _activationMouseDown;
    private bool _rudderDown;
    private bool _suspended;

    public InputRouter(FlightController flight, ButtonActionRunner actions, Func<bool> isSimFocused, AppSettings settings)
    {
        _flight = flight;
        _actions = actions;
        _isSimFocused = isSimFocused;
        _settings = settings;
    }

    /// <summary>Raised when mouse yoke was switched off because the simulator lost focus.</summary>
    public event EventHandler? FocusLost;

    /// <summary>Ignore all input, for example while the settings window is open.</summary>
    public bool Suspended
    {
        get => _suspended;
        set
        {
            _suspended = value;
            if (value)
                ReleaseHeld();
        }
    }

    /// <summary>Skip the focus check. Used in test mode, where there is no simulator window.</summary>
    public bool IgnoreFocus { get; set; }

    public bool InputAllowed =>
        !_suspended && (IgnoreFocus || !_settings.OnlyWhenSimFocused || _isSimFocused());

    public bool OnMouseButton(MouseButton button, bool down, KeyModifiers modifiers)
    {
        if (button == MouseButton.None)
            return false;
        return down ? MouseDown(button, modifiers) : MouseUp(button);
    }

    public bool OnWheel(int delta) => InputAllowed && _flight.OnWheel(delta);

    /// <summary>
    /// The mouse moved by this many pixels. Returns true in relative mode
    /// while mouse yoke is on: the movement went to the controls, and the
    /// cursor should stay where it is.
    /// </summary>
    public bool OnMouseMove(int dx, int dy)
    {
        if (!_flight.CapturesMovement)
            return false;
        if (dx != 0 || dy != 0)
            _flight.OnMouseMove(dx, dy);
        return true;
    }

    public bool OnKey(int virtualKey, bool down, KeyModifiers modifiers)
    {
        var activation = _settings.Activation;
        bool isActivationKey = activation.Kind == BindingKind.Key && virtualKey == activation.KeyCode;

        if (down && virtualKey == EscapeKey && !isActivationKey && _flight.YokeActive)
        {
            // Esc opens the simulator menu, which needs a free cursor. The
            // key still reaches the simulator.
            ReleaseHeld();
            _flight.Deactivate();
            return false;
        }

        if (!isActivationKey)
            return false;

        if (down)
        {
            // Windows repeats key-down while a key is held. Only the first one counts.
            if (_activationKeyDown)
                return true;
            if (!InputAllowed || activation.Modifiers != modifiers)
                return false;
            _activationKeyDown = true;
            ActivationPressed();
            return true;
        }

        if (!_activationKeyDown)
            return false;
        _activationKeyDown = false;
        ActivationReleased();
        return true;
    }

    /// <summary>Call once per frame. Switches mouse yoke off if input is no longer allowed.</summary>
    public void Tick()
    {
        if (_flight.YokeActive && !InputAllowed)
        {
            ReleaseHeld();
            _flight.Deactivate();
            FocusLost?.Invoke(this, EventArgs.Empty);
        }
    }

    public void ApplySettings(AppSettings settings)
    {
        ReleaseHeld();
        _settings = settings;
    }

    private bool MouseDown(MouseButton button, KeyModifiers modifiers)
    {
        if (!InputAllowed)
            return false;

        if (_settings.Activation.MatchesMouse(button, modifiers))
        {
            _activationMouseDown = true;
            ActivationPressed();
            return Swallow(button);
        }

        if (_flight.YokeActive && _settings.Rudder.Enabled && button == _settings.Rudder.Button)
        {
            _rudderDown = true;
            _flight.SetRudderHeld(true);
            return Swallow(button);
        }

        var action = FindAction(button, modifiers);
        if (action is not null && (_flight.YokeActive || !_settings.ButtonActionsOnlyWhileYokeActive))
        {
            _heldActions[button] = action;
            _actions.Press(action);
            return Swallow(button);
        }

        return false;
    }

    private bool MouseUp(MouseButton button)
    {
        // Button-up is handled even when input is not allowed, so nothing
        // stays stuck down after the simulator loses focus.
        bool swallowed = _swallowed.Remove(button);

        if (_activationMouseDown && button == _settings.Activation.Button)
        {
            _activationMouseDown = false;
            ActivationReleased();
        }
        if (_rudderDown && button == _settings.Rudder.Button)
        {
            _rudderDown = false;
            _flight.SetRudderHeld(false);
        }
        if (_heldActions.Remove(button, out var action))
            _actions.Release(action);

        return swallowed;
    }

    private void ActivationPressed()
    {
        if (_settings.ActivationMode == ActivationMode.Hold)
            _flight.Activate();
        else
            _flight.Toggle();
    }

    private void ActivationReleased()
    {
        if (_settings.ActivationMode == ActivationMode.Hold)
            _flight.Deactivate();
    }

    private ButtonAction? FindAction(MouseButton button, KeyModifiers modifiers) =>
        _settings.ButtonActions.FirstOrDefault(a => a.IsValid && a.Trigger.MatchesMouse(button, modifiers));

    private bool Swallow(MouseButton button)
    {
        // The matching button-up has to be hidden as well, or the simulator
        // sees an up without a down.
        _swallowed.Add(button);
        return true;
    }

    private void ReleaseHeld()
    {
        _actions.ReleaseAll();
        _heldActions.Clear();
        if (_rudderDown)
        {
            _rudderDown = false;
            _flight.SetRudderHeld(false);
        }
    }
}
