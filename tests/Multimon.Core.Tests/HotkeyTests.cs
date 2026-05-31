using Multimon.Core.Models;

namespace Multimon.Core.Tests;

public class HotkeyTests
{
    [Theory]
    [InlineData("Ctrl+Alt+1", true, true, false, false, "1")]
    [InlineData("ctrl + shift + F5", true, false, true, false, "F5")]
    [InlineData("Win+D", false, false, false, true, "D")]
    [InlineData("Control+Alt+Delete", true, true, false, false, "Delete")]
    public void TryParse_ParsesModifiersAndKey(
        string input, bool ctrl, bool alt, bool shift, bool win, string key)
    {
        Assert.True(Hotkey.TryParse(input, out var hotkey));
        Assert.Equal(new Hotkey(ctrl, alt, shift, win, key), hotkey);
    }

    [Theory]
    [InlineData("")]
    [InlineData(null)]
    [InlineData("Ctrl+Alt")]   // modifiers only, no key
    public void TryParse_RejectsInvalid(string? input)
    {
        Assert.False(Hotkey.TryParse(input, out var hotkey));
        Assert.Null(hotkey);
    }

    [Fact]
    public void ToString_RendersReadableCombo()
    {
        Assert.Equal("Ctrl + Alt + 1", new Hotkey(true, true, false, false, "1").ToString());
        Assert.Equal("Win + D", new Hotkey(false, false, false, true, "D").ToString());
    }
}
