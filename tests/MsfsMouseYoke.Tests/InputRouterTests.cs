using MsfsMouseYoke.Core.Input;
using MsfsMouseYoke.Core.Settings;

namespace MsfsMouseYoke.Tests;

public class InputRouterTests
{
    private const int KeyY = 0x59;

    [Fact]
    public void Activation_button_toggles_and_is_hidden_from_the_sim()
    {
        var rig = new Rig();

        Assert.True(rig.Click(MouseButton.Middle));
        Assert.True(rig.Flight.YokeActive);

        Assert.True(rig.Click(MouseButton.Middle));
        Assert.False(rig.Flight.YokeActive);
    }

    [Fact]
    public void Activation_needs_the_same_modifiers()
    {
        var rig = new Rig();
        Assert.False(rig.Click(MouseButton.Middle, KeyModifiers.Ctrl));
        Assert.False(rig.Flight.YokeActive);
    }

    [Fact]
    public void Input_is_ignored_when_the_sim_is_not_focused()
    {
        var rig = new Rig { SimFocused = false };
        Assert.False(rig.Click(MouseButton.Middle));
        Assert.False(rig.Flight.YokeActive);
    }

    [Fact]
    public void Focus_check_can_be_skipped()
    {
        var rig = new Rig { SimFocused = false };
        rig.Router.IgnoreFocus = true;
        rig.Click(MouseButton.Middle);
        Assert.True(rig.Flight.YokeActive);

        var noCheck = new Rig(s => s.OnlyWhenSimFocused = false) { SimFocused = false };
        noCheck.Click(MouseButton.Middle);
        Assert.True(noCheck.Flight.YokeActive);
    }

    [Fact]
    public void Losing_focus_switches_mouse_yoke_off()
    {
        var rig = new Rig();
        bool raised = false;
        rig.Router.FocusLost += (_, _) => raised = true;
        rig.Click(MouseButton.Middle);

        rig.SimFocused = false;
        rig.Router.Tick();

        Assert.False(rig.Flight.YokeActive);
        Assert.True(raised);
    }

    [Fact]
    public void Hold_mode_is_on_only_while_held()
    {
        var rig = new Rig(s => s.ActivationMode = ActivationMode.Hold);

        rig.Router.OnMouseButton(MouseButton.Middle, true, KeyModifiers.None);
        Assert.True(rig.Flight.YokeActive);

        rig.Router.OnMouseButton(MouseButton.Middle, false, KeyModifiers.None);
        Assert.False(rig.Flight.YokeActive);
    }

    [Fact]
    public void Rudder_button_is_only_taken_while_the_yoke_is_on()
    {
        var rig = new Rig();
        Assert.False(rig.Router.OnMouseButton(MouseButton.Left, true, KeyModifiers.None));
        Assert.False(rig.Router.OnMouseButton(MouseButton.Left, false, KeyModifiers.None));

        rig.Click(MouseButton.Middle);
        Assert.True(rig.Router.OnMouseButton(MouseButton.Left, true, KeyModifiers.None));
        Assert.True(rig.Flight.RudderHeld);
        Assert.True(rig.Router.OnMouseButton(MouseButton.Left, false, KeyModifiers.None));
        Assert.False(rig.Flight.RudderHeld);
    }

    [Fact]
    public void Swallowed_down_also_swallows_the_up_after_focus_is_lost()
    {
        var rig = new Rig();
        rig.Click(MouseButton.Middle);
        rig.Router.OnMouseButton(MouseButton.Left, true, KeyModifiers.None);

        rig.SimFocused = false;
        rig.Router.Tick();

        Assert.False(rig.Flight.RudderHeld);
        Assert.True(rig.Router.OnMouseButton(MouseButton.Left, false, KeyModifiers.None));
    }

    [Fact]
    public void Button_action_sends_its_event()
    {
        var rig = new Rig(s => s.ButtonActions.Add(new ButtonAction
        {
            Trigger = InputBinding.ForMouse(MouseButton.Forward),
            Action = "GEAR_TOGGLE",
        }));

        Assert.True(rig.Click(MouseButton.Forward));
        Assert.Equal(("GEAR_TOGGLE", 0u), Assert.Single(rig.Sim.SentEvents));
    }

    [Fact]
    public void Button_action_can_wait_for_mouse_yoke()
    {
        var rig = new Rig(s =>
        {
            s.ButtonActionsOnlyWhileYokeActive = true;
            s.ButtonActions.Add(new ButtonAction { Trigger = InputBinding.ForMouse(MouseButton.Back), Action = "FLAPS_INCR" });
        });

        Assert.False(rig.Click(MouseButton.Back));
        rig.Click(MouseButton.Middle);
        Assert.True(rig.Click(MouseButton.Back));
        Assert.Single(rig.Sim.SentEvents);
    }

    [Fact]
    public void Repeating_action_repeats_until_released()
    {
        var rig = new Rig(s => s.ButtonActions.Add(new ButtonAction
        {
            Trigger = InputBinding.ForMouse(MouseButton.Back),
            Action = "BRAKES",
            RepeatWhileHeld = true,
        }));

        rig.Router.OnMouseButton(MouseButton.Back, true, KeyModifiers.None);
        rig.Actions.Tick(0.25);
        Assert.Equal(3, rig.Sim.SentEvents.Count);

        rig.Router.OnMouseButton(MouseButton.Back, false, KeyModifiers.None);
        rig.Actions.Tick(1.0);
        Assert.Equal(3, rig.Sim.SentEvents.Count);
    }

    [Fact]
    public void App_action_toggles_the_yoke()
    {
        var rig = new Rig(s => s.ButtonActions.Add(new ButtonAction
        {
            Trigger = InputBinding.ForMouse(MouseButton.Forward),
            Action = AppActions.ToggleYoke,
        }));

        rig.Click(MouseButton.Forward);
        Assert.True(rig.Flight.YokeActive);
        Assert.Empty(rig.Sim.SentEvents);
    }

    [Fact]
    public void Keyboard_activation_ignores_key_repeat()
    {
        var rig = new Rig(s => s.Activation = InputBinding.ForKey(KeyY, KeyModifiers.Ctrl));

        Assert.True(rig.Router.OnKey(KeyY, true, KeyModifiers.Ctrl));
        Assert.True(rig.Router.OnKey(KeyY, true, KeyModifiers.Ctrl));
        Assert.True(rig.Router.OnKey(KeyY, true, KeyModifiers.Ctrl));
        Assert.True(rig.Router.OnKey(KeyY, false, KeyModifiers.Ctrl));

        Assert.True(rig.Flight.YokeActive);
    }

    [Fact]
    public void Other_keys_pass_through()
    {
        var rig = new Rig(s => s.Activation = InputBinding.ForKey(KeyY));
        Assert.False(rig.Router.OnKey(0x41, true, KeyModifiers.None));
        Assert.False(rig.Router.OnKey(KeyY, true, KeyModifiers.Shift));
        Assert.False(rig.Flight.YokeActive);
    }

    [Fact]
    public void Wheel_is_left_alone_unless_throttle_wants_it()
    {
        var rig = new Rig(s => s.Throttle.Enabled = true);
        Assert.False(rig.Router.OnWheel(120));

        rig.Click(MouseButton.Middle);
        Assert.True(rig.Router.OnWheel(120));
    }

    [Fact]
    public void Suspending_releases_the_rudder()
    {
        var rig = new Rig();
        rig.Click(MouseButton.Middle);
        rig.Router.OnMouseButton(MouseButton.Left, true, KeyModifiers.None);

        rig.Router.Suspended = true;

        Assert.False(rig.Flight.RudderHeld);
        Assert.False(rig.Click(MouseButton.Middle));
    }
}
