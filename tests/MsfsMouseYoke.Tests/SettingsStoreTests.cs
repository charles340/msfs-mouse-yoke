using MsfsMouseYoke.Core.Input;
using MsfsMouseYoke.Core.Settings;

namespace MsfsMouseYoke.Tests;

public sealed class SettingsStoreTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "msfs-mouse-yoke-tests", Guid.NewGuid().ToString("N"));

    private string SettingsPath => Path.Combine(_dir, "settings.json");

    public void Dispose()
    {
        if (Directory.Exists(_dir))
            Directory.Delete(_dir, recursive: true);
    }

    [Fact]
    public void Missing_file_gives_defaults_that_need_setup()
    {
        var settings = new SettingsStore(SettingsPath).Load();
        Assert.True(settings.NeedsSetup);
        Assert.True(settings.Rudder.Enabled);
        Assert.False(settings.Throttle.Enabled);
    }

    [Fact]
    public void Saved_settings_load_back()
    {
        var store = new SettingsStore(SettingsPath);
        var settings = new AppSettings
        {
            Activation = InputBinding.ForMouse(MouseButton.Middle),
            ActivationMode = ActivationMode.Hold,
            Yoke = { Deadzone = 0.05, InvertPitch = true },
            Rudder = { Button = MouseButton.Right, DeflectionDistance = 150 },
            Throttle = { Enabled = true, StepPercent = 2.5 },
        };

        store.Save(settings);
        var loaded = store.Load();

        Assert.Equal(InputBinding.ForMouse(MouseButton.Middle), loaded.Activation);
        Assert.Equal(ActivationMode.Hold, loaded.ActivationMode);
        Assert.Equal(0.05, loaded.Yoke.Deadzone);
        Assert.True(loaded.Yoke.InvertPitch);
        Assert.Equal(MouseButton.Right, loaded.Rudder.Button);
        Assert.Equal(150, loaded.Rudder.DeflectionDistance);
        Assert.True(loaded.Throttle.Enabled);
        Assert.Equal(2.5, loaded.Throttle.StepPercent);
    }

    [Fact]
    public void Bindings_are_stored_as_text()
    {
        var json = SettingsStore.Serialize(new AppSettings { Activation = InputBinding.ForKey(0x59, KeyModifiers.Ctrl) });
        Assert.Contains("\"activation\": \"Ctrl+Y\"", json);
        Assert.Contains("\"activationMode\": \"Toggle\"", json);
    }

    [Fact]
    public void Broken_file_is_backed_up_and_defaults_load()
    {
        Directory.CreateDirectory(_dir);
        File.WriteAllText(SettingsPath, "{ this is not json");

        var store = new SettingsStore(SettingsPath);
        var settings = store.Load();

        Assert.True(settings.NeedsSetup);
        Assert.NotNull(store.LoadError);
        Assert.True(File.Exists(SettingsPath + ".bad"));
    }

    [Fact]
    public void Partial_file_keeps_defaults_and_clamps_values()
    {
        var settings = SettingsStore.Deserialize("""
            {
              // comments are allowed
              "activation": "MouseBack",
              "updateRateHz": 1000,
              "yoke": { "curve": 9 },
              "rudder": null,
            }
            """);

        Assert.Equal(InputBinding.ForMouse(MouseButton.Back), settings.Activation);
        Assert.Equal(120, settings.UpdateRateHz);
        Assert.Equal(3.0, settings.Yoke.Curve);
        Assert.NotNull(settings.Rudder);
        Assert.Equal(200, settings.Rudder.DeflectionDistance);
    }

    [Fact]
    public void New_settings_use_relative_mode_with_the_indicator_on_auto()
    {
        var settings = new SettingsStore(SettingsPath).Load();
        Assert.Equal(MouseMode.Relative, settings.MouseMode);
        Assert.Equal(IndicatorMode.Auto, settings.Indicator);
        Assert.True(settings.SoundCues);
        Assert.Equal(600, settings.Yoke.MouseTravel);
    }

    [Theory]
    [InlineData("false", IndicatorMode.Off)]
    [InlineData("true", IndicatorMode.Auto)]
    public void Version_1_indicator_setting_carries_over(string showIndicator, IndicatorMode expected)
    {
        var settings = SettingsStore.Deserialize($$"""{ "version": 1, "showIndicator": {{showIndicator}} }""");

        Assert.Equal(expected, settings.Indicator);
        Assert.Equal(AppSettings.CurrentVersion, settings.Version);
        Assert.DoesNotContain("showIndicator", SettingsStore.Serialize(settings));
    }

    [Fact]
    public void Mouse_travel_is_clamped()
    {
        var settings = SettingsStore.Deserialize("""{ "yoke": { "mouseTravel": 5 } }""");
        Assert.Equal(100, settings.Yoke.MouseTravel);
    }

    [Fact]
    public void Clone_is_a_deep_copy()
    {
        var original = new AppSettings();
        var copy = original.Clone();
        copy.Yoke.InvertRoll = true;
        Assert.False(original.Yoke.InvertRoll);
    }
}
