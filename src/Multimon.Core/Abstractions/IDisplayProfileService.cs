using Multimon.Core.Models;

namespace Multimon.Core.Abstractions;

/// <summary>
/// Reads and applies the live monitor configuration. The Windows implementation wraps
/// the CCD interop and the adapter-id matching heuristics; nothing else in the app sees
/// those details.
/// </summary>
public interface IDisplayProfileService
{
    /// <summary>Captures the current active monitor configuration.</summary>
    DisplaySetup CaptureCurrent();

    /// <summary>Applies a previously captured configuration, re-matching adapter ids as needed.</summary>
    ApplyResult Apply(DisplaySetup setup);
}
