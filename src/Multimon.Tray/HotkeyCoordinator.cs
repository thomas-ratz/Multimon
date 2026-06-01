using Multimon.Core;
using Multimon.Core.Abstractions;

namespace Multimon.Tray;

/// <summary>
/// Keeps the global hotkey registrations in sync with the saved profiles. Both the tray and
/// the editor change hotkeys, so registration lives here and either can call
/// <see cref="Refresh"/> after a change. A hotkey press routes through the supplied apply
/// action (the safe-apply path), so hotkey switches get the same confirm/revert behaviour.
/// </summary>
public sealed class HotkeyCoordinator(ProfileManager manager, IHotkeyService hotkeys, Action<string> onApply)
{
    private readonly ProfileManager _manager = manager;
    private readonly IHotkeyService _hotkeys = hotkeys;
    private readonly Action<string> _onApply = onApply;

    public void Refresh()
    {
        _hotkeys.UnregisterAll();
        foreach (var profile in _manager.GetProfiles())
        {
            if (profile.Hotkey is { } hotkey)
            {
                var name = profile.Name;
                _hotkeys.Register(name, hotkey, () => _onApply(name));
            }
        }
    }

    /// <summary>
    /// Temporarily removes all global hotkeys. Used while recording a new hotkey so the keys go
    /// to the editor instead of firing (and applying) an existing registration. Pair with
    /// <see cref="Resume"/>.
    /// </summary>
    public void Suspend() => _hotkeys.UnregisterAll();

    /// <summary>Re-registers all hotkeys after a <see cref="Suspend"/>.</summary>
    public void Resume() => Refresh();
}
