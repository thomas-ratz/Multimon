namespace Multimon.Core.Models;

/// <summary>
/// Per-profile audio configuration. Reserved for v3 (switching the default playback
/// device when a profile is applied). Present now so the profile format and storage
/// already carry the slot; currently always null on saved profiles.
/// </summary>
public sealed class AudioSetup
{
    /// <summary>The Windows endpoint device id to make the default output, or null.</summary>
    public string? OutputDeviceId { get; init; }

    /// <summary>Friendly device name, kept for display and as a fallback match key.</summary>
    public string? OutputDeviceName { get; init; }
}
