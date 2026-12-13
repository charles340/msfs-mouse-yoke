using MsfsMouseYoke.Core.Input;
using MsfsMouseYoke.Core.Settings;

namespace MsfsMouseYoke.Tests;

public class SimEventCatalogTests
{
    [Theory]
    [InlineData("GEAR_TOGGLE")]
    [InlineData("A32NX.FCU_AP_1_PUSH")]
    [InlineData("flaps_incr")]
    public void Accepts_event_names(string name)
    {
        Assert.True(SimEventCatalog.IsValidEventName(name));
    }

    [Theory]
    [InlineData("")]
    [InlineData("GEAR TOGGLE")]
    [InlineData("1GEAR")]
    [InlineData("GEAR.")]
    [InlineData("app:toggle-yoke")]
    public void Rejects_bad_event_names(string name)
    {
        Assert.False(SimEventCatalog.IsValidEventName(name));
    }

    [Fact]
    public void App_actions_count_as_valid_actions()
    {
        Assert.True(SimEventCatalog.IsValidAction(AppActions.ToggleYoke));
        Assert.False(SimEventCatalog.IsValidAction("app:unknown"));
    }

    [Fact]
    public void Catalog_names_are_unique_and_valid()
    {
        var names = SimEventCatalog.Common.Select(e => e.Name).ToList();
        Assert.Equal(names.Count, names.Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Assert.All(names, n => Assert.True(SimEventCatalog.IsValidAction(n), n));
    }

    [Fact]
    public void Action_needs_a_mouse_trigger()
    {
        var keyTrigger = new ButtonAction { Trigger = InputBinding.ForKey(0x41), Action = "GEAR_TOGGLE" };
        var mouseTrigger = new ButtonAction { Trigger = InputBinding.ForMouse(MouseButton.Back), Action = "GEAR_TOGGLE" };
        Assert.False(keyTrigger.IsValid);
        Assert.True(mouseTrigger.IsValid);
    }
}
