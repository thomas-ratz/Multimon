using Multimon.Core.Abstractions;
using Multimon.Core.Models;

namespace Multimon.Core;

/// <summary>
/// Coordinates the domain operations against the platform services. This is the testable
/// heart of the app: it has no knowledge of Windows, WPF, or the CLI.
/// </summary>
public sealed class ProfileManager(
    IProfileStore store,
    IDisplayProfileService displayService,
    IAudioDeviceService? audioService = null,
    IDisplayHdrService? hdrService = null)
{
    private readonly IProfileStore _store = store;
    private readonly IDisplayProfileService _displayService = displayService;
    private readonly IAudioDeviceService? _audioService = audioService;
    private readonly IDisplayHdrService? _hdrService = hdrService;

    public IReadOnlyList<Profile> GetProfiles() => _store.LoadAll();

    public Profile? GetProfile(string name) => _store.Load(name);

    public bool Exists(string name) => _store.Exists(name);

    /// <summary>
    /// Applies the named profile's display configuration and then, if successful, its audio
    /// output and HDR. Callers that need the audio/HDR step to lag the display change (so a
    /// just-activated endpoint has time to come up) can instead call <see cref="ApplyDisplay"/>
    /// followed by <see cref="ApplySecondary"/> on a delay.
    /// </summary>
    public ApplyResult Apply(string name)
    {
        var result = ApplyDisplay(name);
        if (result.Success)
            ApplySecondary(name);
        return result;
    }

    /// <summary>Applies only the named profile's display configuration.</summary>
    public ApplyResult ApplyDisplay(string name)
    {
        var profile = _store.Load(name);
        if (profile is null)
            return ApplyResult.Fail($"Profile '{name}' does not exist.");

        return _displayService.Apply(profile.Display);
    }

    /// <summary>
    /// Applies the profile's opt-in audio output and HDR (both best-effort). Intended to run
    /// shortly after the display is active, when a newly-enabled monitor's audio endpoint and
    /// HDR capability have come up. A failure here never affects the display switch.
    /// </summary>
    public void ApplySecondary(string name)
    {
        var profile = _store.Load(name);
        if (profile is null)
            return;

        if (profile.Audio?.OutputDeviceId is { Length: > 0 } deviceId && _audioService is not null)
        {
            try
            {
                _audioService.SetDefaultOutput(deviceId);
            }
            catch
            {
                // The audio device may still be coming up or have been unplugged.
            }
        }

        if (_hdrService is not null)
            ApplyHdr(profile.Display);
    }

    private void ApplyHdr(DisplaySetup display)
    {
        foreach (var path in display.Paths)
        {
            if (!path.Enabled || path.HdrEnabled is not bool wanted)
                continue;

            var index = (int)path.Target.ModeInfoIdx;
            var name = index >= 0 && index < display.Monitors.Count ? display.Monitors[index].FriendlyName : null;
            if (string.IsNullOrEmpty(name))
                continue;

            try
            {
                _hdrService!.SetEnabled(name, wanted);
            }
            catch
            {
                // Best-effort: a monitor may not currently be connected.
            }
        }
    }

    /// <summary>Sets or clears the audio output a profile switches to when applied.</summary>
    public void SetAudioOutput(string name, AudioSetup? audio)
    {
        var profile = _store.Load(name)
            ?? throw new InvalidOperationException($"Profile '{name}' does not exist.");
        profile.Audio = audio;
        _store.Save(profile);
    }

    /// <summary>Captures the current monitor configuration and saves it as a profile.</summary>
    public Profile SaveCurrentAs(string name, Hotkey? hotkey = null)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Profile name must not be empty.", nameof(name));

        var profile = new Profile
        {
            Name = name.Trim(),
            Hotkey = hotkey,
            Display = _displayService.CaptureCurrent(),
        };
        _store.Save(profile);
        return profile;
    }

    public void Delete(string name) => _store.Delete(name);

    /// <summary>Renames a profile, preserving its settings. Throws if the new name is taken.</summary>
    public void Rename(string oldName, string newName)
    {
        newName = newName.Trim();
        if (string.IsNullOrWhiteSpace(newName))
            throw new ArgumentException("Profile name must not be empty.", nameof(newName));

        if (!string.Equals(oldName, newName, StringComparison.OrdinalIgnoreCase) && _store.Exists(newName))
            throw new InvalidOperationException($"A profile named '{newName}' already exists.");

        var profile = _store.Load(oldName)
            ?? throw new InvalidOperationException($"Profile '{oldName}' does not exist.");

        profile.Name = newName;
        _store.Save(profile);

        if (!string.Equals(oldName, newName, StringComparison.OrdinalIgnoreCase))
            _store.Delete(oldName);
    }

    /// <summary>Writes an edited monitor arrangement back into a profile and saves it.</summary>
    public void SaveArrangement(string name, IReadOnlyList<MonitorTile> tiles)
    {
        var profile = _store.Load(name)
            ?? throw new InvalidOperationException($"Profile '{name}' does not exist.");
        profile.Display = DisplayArrangement.WithPositions(profile.Display, tiles);
        _store.Save(profile);
    }

    /// <summary>
    /// Sets or clears the hotkey on an existing profile. A hotkey is unique across profiles:
    /// assigning a combination already used elsewhere clears it from that other profile.
    /// </summary>
    public void SetHotkey(string name, Hotkey? hotkey)
    {
        var profile = _store.Load(name)
            ?? throw new InvalidOperationException($"Profile '{name}' does not exist.");

        if (hotkey is not null)
        {
            foreach (var other in _store.LoadAll())
            {
                if (!string.Equals(other.Name, name, StringComparison.OrdinalIgnoreCase)
                    && other.Hotkey == hotkey)
                {
                    other.Hotkey = null;
                    _store.Save(other);
                }
            }
        }

        profile.Hotkey = hotkey;
        _store.Save(profile);
    }
}
