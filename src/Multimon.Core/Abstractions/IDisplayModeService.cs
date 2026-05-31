using Multimon.Core.Models;

namespace Multimon.Core.Abstractions;

/// <summary>
/// Enumerates the modes (resolution + refresh rate) supported by currently-connected
/// monitors, so the editor can offer real choices. Matching is by EDID friendly name; a
/// monitor that is not currently connected returns an empty list.
/// </summary>
public interface IDisplayModeService
{
    IReadOnlyList<ScreenMode> GetSupportedModes(string monitorFriendlyName);
}
