namespace Multimon.Core.Models;

/// <summary>
/// A named, switchable workspace: a saved display layout, an optional hotkey, and
/// (later) an audio setup. This is the unit the user saves, applies, and manages.
/// </summary>
public sealed class Profile
{
    public required string Name { get; set; }

    /// <summary>Optional global hotkey that applies this profile. Null means none.</summary>
    public Hotkey? Hotkey { get; set; }

    /// <summary>The captured monitor configuration to restore when applied.</summary>
    public required DisplaySetup Display { get; set; }

    /// <summary>Reserved for v3. Null on all v1 profiles.</summary>
    public AudioSetup? Audio { get; set; }
}
