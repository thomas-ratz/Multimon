namespace Multimon.Core.Models;

/// <summary>
/// User-facing application settings (distinct from per-profile data). Persisted as a single
/// JSON file by the platform layer.
/// </summary>
public sealed class AppSettings
{
    /// <summary>
    /// When true, applying a profile shows a "keep these changes?" countdown that reverts to
    /// the previous configuration unless confirmed — the safety net against an unusable layout.
    /// On by default; power users can turn it off for instant hotkey switching.
    /// </summary>
    public bool ConfirmDisplayChanges { get; set; } = true;
}
