namespace Multimon.Core.Models;

/// <summary>A system audio endpoint (e.g. an output device) that a profile can switch to.</summary>
public sealed class AudioDevice
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public bool IsDefault { get; init; }

    /// <summary>
    /// Whether the endpoint is currently live. False for a device that is present but off (for
    /// example HDMI audio on a monitor that is currently turned off) — still selectable for a
    /// profile, since applying the profile turns the display on and the endpoint becomes live.
    /// </summary>
    public bool IsActive { get; init; } = true;

    public override string ToString() => IsActive ? Name : $"{Name}  (off)";
}
