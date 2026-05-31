namespace Multimon.Core.Models;

/// <summary>
/// Which adapter-id matching strategy succeeded when applying a setup. The display
/// config API rejects saved configs whose adapter ids have drifted since capture, so
/// apply walks progressively more aggressive re-matching strategies until one works.
/// </summary>
public enum ApplyStrategy
{
    /// <summary>Applied as captured, no re-matching needed.</summary>
    Direct,
    /// <summary>Re-matched adapter ids by stable source/target ids.</summary>
    IdMatch,
    /// <summary>Re-matched by EDID monitor friendly name / device path.</summary>
    FriendlyNameMatch,
    /// <summary>Re-matched by replacing all references to each drifted adapter id.</summary>
    AggressiveIdMatch,
}

/// <summary>Outcome of applying a <see cref="DisplaySetup"/>.</summary>
public sealed class ApplyResult
{
    public bool Success { get; private init; }

    /// <summary>The strategy that succeeded, when <see cref="Success"/> is true.</summary>
    public ApplyStrategy? Strategy { get; private init; }

    /// <summary>Human-readable detail, primarily for failures.</summary>
    public string? Message { get; private init; }

    public static ApplyResult Ok(ApplyStrategy strategy) =>
        new() { Success = true, Strategy = strategy };

    public static ApplyResult Fail(string message) =>
        new() { Success = false, Message = message };
}
