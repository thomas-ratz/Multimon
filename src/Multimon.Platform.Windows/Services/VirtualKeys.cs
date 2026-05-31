namespace Multimon.Platform.Windows.Services;

/// <summary>Resolves Multimon's platform-neutral key tokens to Win32 virtual-key codes.</summary>
internal static class VirtualKeys
{
    private static readonly Dictionary<string, uint> Named = new(StringComparer.OrdinalIgnoreCase)
    {
        ["space"] = 0x20,
        ["enter"] = 0x0D,
        ["return"] = 0x0D,
        ["tab"] = 0x09,
        ["esc"] = 0x1B,
        ["escape"] = 0x1B,
        ["backspace"] = 0x08,
        ["insert"] = 0x2D,
        ["delete"] = 0x2E,
        ["del"] = 0x2E,
        ["home"] = 0x24,
        ["end"] = 0x23,
        ["pageup"] = 0x21,
        ["pagedown"] = 0x22,
        ["left"] = 0x25,
        ["up"] = 0x26,
        ["right"] = 0x27,
        ["down"] = 0x28,
        ["printscreen"] = 0x2C,
        ["pause"] = 0x13,
    };

    public static bool TryResolve(string key, out uint virtualKey)
    {
        virtualKey = 0;
        if (string.IsNullOrWhiteSpace(key))
            return false;

        key = key.Trim();

        // Function keys F1..F24.
        if ((key[0] is 'F' or 'f') && key.Length > 1
            && int.TryParse(key.AsSpan(1), out var fn) && fn is >= 1 and <= 24)
        {
            virtualKey = (uint)(0x70 + (fn - 1));
            return true;
        }

        // Single digit or letter maps directly to its ASCII code.
        if (key.Length == 1)
        {
            var c = char.ToUpperInvariant(key[0]);
            if (c is >= '0' and <= '9' or >= 'A' and <= 'Z')
            {
                virtualKey = c;
                return true;
            }
        }

        return Named.TryGetValue(key, out virtualKey);
    }
}
