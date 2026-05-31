namespace Multimon.Core.Models;

/// <summary>A system audio endpoint (e.g. an output device) that a profile can switch to.</summary>
public sealed class AudioDevice
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public bool IsDefault { get; init; }

    public override string ToString() => Name;
}
