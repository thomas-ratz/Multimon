using System.Text;

namespace Multimon.Core.Models;

/// <summary>
/// A global hotkey combination. Stored in a profile and registered by the platform
/// hotkey service. The key is represented as a platform-neutral token (for example
/// "1", "F5", "A"); the platform layer resolves it to a virtual-key code.
/// </summary>
public sealed record Hotkey(bool Ctrl, bool Alt, bool Shift, bool Win, string Key)
{
    /// <summary>Renders the combination as a display string, for example "Ctrl + Alt + 1".</summary>
    public override string ToString()
    {
        var parts = new List<string>(4);
        if (Ctrl) parts.Add("Ctrl");
        if (Alt) parts.Add("Alt");
        if (Shift) parts.Add("Shift");
        if (Win) parts.Add("Win");
        parts.Add(Key);
        return string.Join(" + ", parts);
    }

    /// <summary>
    /// Parses a combination such as "Ctrl+Alt+1" or "Ctrl + Shift + F5". Modifiers are
    /// matched case-insensitively; the final non-modifier token is the key.
    /// </summary>
    public static bool TryParse(string? value, out Hotkey? hotkey)
    {
        hotkey = null;
        if (string.IsNullOrWhiteSpace(value))
            return false;

        bool ctrl = false, alt = false, shift = false, win = false;
        string? key = null;

        foreach (var raw in value.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            switch (raw.ToLowerInvariant())
            {
                case "ctrl" or "control": ctrl = true; break;
                case "alt": alt = true; break;
                case "shift": shift = true; break;
                case "win" or "windows": win = true; break;
                default: key = raw; break;
            }
        }

        if (string.IsNullOrEmpty(key))
            return false;

        hotkey = new Hotkey(ctrl, alt, shift, win, key);
        return true;
    }
}
