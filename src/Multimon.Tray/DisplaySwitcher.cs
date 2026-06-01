using System.Windows;
using Multimon.Core;
using Multimon.Core.Abstractions;
using Multimon.Core.Models;
using Multimon.Tray.Dialogs;

namespace Multimon.Tray;

/// <summary>
/// Applies profiles with a safety net. Before applying it captures the live configuration;
/// after a successful apply, if "Confirm display changes" is on, it shows a countdown and
/// reverts to the captured configuration unless the user confirms. This is the single entry
/// point every "switch now" trigger uses — tray quick-apply, the editor, and hotkeys — so
/// they all behave identically.
/// </summary>
public sealed class DisplaySwitcher(
    ProfileManager manager,
    IDisplayProfileService display,
    ISettingsStore settings)
{
    // Audio/HDR are applied this long after the display change, giving a just-activated
    // monitor's audio endpoint and HDR capability time to come up before we target them.
    private const int SecondaryDelayMs = 1500;

    private readonly ProfileManager _manager = manager;
    private readonly IDisplayProfileService _display = display;
    private readonly ISettingsStore _settings = settings;

    /// <summary>Raised after any apply attempt with a user-facing message and success flag.</summary>
    public event Action<string, bool>? Notified;

    /// <summary>Raised after the active configuration changed, so open UI can refresh markers.</summary>
    public event Action? Applied;

    /// <summary>Supplies the window that owns the countdown dialog (may be null = unowned).</summary>
    public Func<Window?>? OwnerProvider { get; set; }

    public ApplyResult Apply(string name)
    {
        DisplaySetup? previous = null;
        try
        {
            previous = _display.CaptureCurrent();
        }
        catch
        {
            // No safety net available if we cannot capture; apply proceeds without revert.
        }

        // Apply the display now; audio/HDR follow on a short delay (see ScheduleSecondary).
        var result = _manager.ApplyDisplay(name);
        if (!result.Success)
        {
            Notified?.Invoke($"Couldn't apply '{name}'. {result.Message}", false);
            return result;
        }

        var confirm = _settings.Load().ConfirmDisplayChanges && previous is not null;
        if (confirm)
        {
            var owner = OwnerProvider?.Invoke();
            var keep = RevertCountdownWindow.Confirm(owner, name);
            if (!keep)
            {
                try
                {
                    _display.Apply(previous!);
                }
                catch
                {
                    // Best-effort revert; the previous config may no longer be applicable.
                }
                // Reverted: skip audio/HDR so we don't switch to a device we just turned back off.
                Notified?.Invoke("Reverted — kept the previous display configuration.", true);
                Applied?.Invoke();
                return result;
            }
        }

        ScheduleSecondary(name);
        Notified?.Invoke($"Applied profile '{name}'.", true);
        Applied?.Invoke();
        return result;
    }

    /// <summary>Runs the audio/HDR step after a short delay, off the UI thread, best-effort.</summary>
    private void ScheduleSecondary(string name) =>
        Task.Delay(SecondaryDelayMs).ContinueWith(
            _ =>
            {
                try
                {
                    _manager.ApplySecondary(name);
                }
                catch
                {
                    // Best-effort; never surfaces as a failure of the display switch.
                }
            },
            TaskScheduler.Default);

    /// <summary>The name of the profile matching the live configuration, or null.</summary>
    public string? ComputeActive()
    {
        try
        {
            return ProfileMatcher.FindActive(_display.CaptureCurrent(), _manager.GetProfiles());
        }
        catch
        {
            return null;
        }
    }
}
