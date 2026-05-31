using Multimon.Core.Models;

namespace Multimon.Core.Abstractions;

/// <summary>
/// Registers global hotkeys. The Windows implementation uses RegisterHotKey on a
/// message-only window, so there is no polling cost while resident.
/// </summary>
public interface IHotkeyService
{
    /// <summary>Registers <paramref name="hotkey"/> to invoke <paramref name="onPressed"/>.</summary>
    void Register(string profileName, Hotkey hotkey, Action onPressed);

    /// <summary>Removes every registered hotkey.</summary>
    void UnregisterAll();
}
