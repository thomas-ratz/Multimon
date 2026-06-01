using Multimon.Core.Models;

namespace Multimon.Core;

/// <summary>
/// Decides which saved profile (if any) matches the live display configuration, so the UI
/// can show "this profile is active". Pure and tolerant: it compares only the enabled
/// displays' identity and geometry (position + size), normalised so the primary sits at the
/// origin. Refresh rate, HDR, and audio are intentionally ignored — they are not always
/// reflectable from a capture, and the layout is what users recognise as "the profile".
/// </summary>
public static class ProfileMatcher
{
    /// <summary>
    /// Returns the name of the first profile whose layout matches <paramref name="live"/>,
    /// or null when none match.
    /// </summary>
    public static string? FindActive(DisplaySetup live, IEnumerable<Profile> profiles)
    {
        var liveSignature = Signature(live);
        if (liveSignature.Count == 0)
            return null;

        foreach (var profile in profiles)
        {
            if (Signature(profile.Display).SetEquals(liveSignature))
                return profile.Name;
        }
        return null;
    }

    /// <summary>True when both setups describe the same enabled-display layout.</summary>
    public static bool Matches(DisplaySetup a, DisplaySetup b)
    {
        var sa = Signature(a);
        return sa.Count > 0 && sa.SetEquals(Signature(b));
    }

    private static HashSet<(uint Target, int X, int Y, int Width, int Height)> Signature(DisplaySetup setup)
    {
        var enabled = DisplayArrangement.FromSetup(setup).Where(t => t.Enabled).ToList();
        var normalised = DisplayArrangement.Normalise(enabled);
        return normalised
            .Select(t => (t.TargetId, t.X, t.Y, t.Width, t.Height))
            .ToHashSet();
    }
}
