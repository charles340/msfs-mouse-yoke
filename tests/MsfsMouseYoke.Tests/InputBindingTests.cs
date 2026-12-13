using MsfsMouseYoke.Core.Input;

namespace MsfsMouseYoke.Tests;

public class InputBindingTests
{
    [Theory]
    [InlineData("Ctrl+Shift+F5", BindingKind.Key, 0x74, MouseButton.None, KeyModifiers.Ctrl | KeyModifiers.Shift)]
    [InlineData("y", BindingKind.Key, 0x59, MouseButton.None, KeyModifiers.None)]
    [InlineData("MouseForward", BindingKind.Mouse, 0, MouseButton.Forward, KeyModifiers.None)]
    [InlineData("alt + mouseback", BindingKind.Mouse, 0, MouseButton.Back, KeyModifiers.Alt)]
    [InlineData("Control+NumPad5", BindingKind.Key, 0x65, MouseButton.None, KeyModifiers.Ctrl)]
    [InlineData("0x5D", BindingKind.Key, 0x5D, MouseButton.None, KeyModifiers.None)]
    public void Parses_valid_text(string text, BindingKind kind, int key, MouseButton button, KeyModifiers mods)
    {
        Assert.True(InputBinding.TryParse(text, out var binding));
        Assert.Equal(new InputBinding(kind, key, button, mods), binding);
    }

    [Theory]
    [InlineData("Ctrl+")]
    [InlineData("Hyper+A")]
    [InlineData("MouseWheel")]
    [InlineData("Mouse3")]
    [InlineData("Shift")]
    [InlineData("NotAKey")]
    public void Rejects_invalid_text(string text)
    {
        Assert.False(InputBinding.TryParse(text, out _));
    }

    [Theory]
    [InlineData("")]
    [InlineData("None")]
    [InlineData(null)]
    public void Empty_text_is_none(string? text)
    {
        Assert.True(InputBinding.TryParse(text, out var binding));
        Assert.True(binding.IsNone);
    }

    [Theory]
    [InlineData("Ctrl+Alt+Space")]
    [InlineData("Shift+MouseMiddle")]
    [InlineData("F12")]
    [InlineData("None")]
    public void Text_round_trips(string text)
    {
        Assert.True(InputBinding.TryParse(text, out var binding));
        Assert.Equal(text, binding.ToString());
    }

    [Fact]
    public void Matching_requires_the_same_modifiers()
    {
        var binding = InputBinding.ForMouse(MouseButton.Back, KeyModifiers.Ctrl);
        Assert.True(binding.MatchesMouse(MouseButton.Back, KeyModifiers.Ctrl));
        Assert.False(binding.MatchesMouse(MouseButton.Back, KeyModifiers.None));
        Assert.False(binding.MatchesMouse(MouseButton.Forward, KeyModifiers.Ctrl));
        Assert.False(binding.MatchesKey(0x41, KeyModifiers.Ctrl));
    }

    [Fact]
    public void Describe_reads_naturally()
    {
        Assert.Equal("Ctrl + Mouse forward (thumb)", InputBinding.ForMouse(MouseButton.Forward, KeyModifiers.Ctrl).Describe());
        Assert.Equal("Not set", InputBinding.None.Describe());
    }
}
