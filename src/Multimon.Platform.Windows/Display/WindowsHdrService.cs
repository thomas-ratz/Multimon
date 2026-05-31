using Multimon.Core.Abstractions;
using Multimon.Platform.Windows.Interop;

namespace Multimon.Platform.Windows.Display;

/// <summary>
/// Windows implementation of <see cref="IDisplayHdrService"/> using the CCD advanced-color
/// device-info calls. Resolves a monitor's EDID friendly name to its live target, then
/// queries or toggles HDR.
/// </summary>
public sealed class WindowsHdrService : IDisplayHdrService
{
    public bool IsSupported(string monitorFriendlyName) =>
        WithTarget(monitorFriendlyName, (adapter, id) => CcdInterop.GetAdvancedColor(adapter, id).Supported);

    public bool IsEnabled(string monitorFriendlyName) =>
        WithTarget(monitorFriendlyName, (adapter, id) => CcdInterop.GetAdvancedColor(adapter, id).Enabled);

    public void SetEnabled(string monitorFriendlyName, bool enabled) =>
        WithTarget(monitorFriendlyName, (adapter, id) =>
        {
            var (supported, current) = CcdInterop.GetAdvancedColor(adapter, id);
            if (supported && current != enabled)
                CcdInterop.SetAdvancedColor(adapter, id, enabled);
            return true;
        });

    private static T WithTarget<T>(string friendlyName, Func<LUID, uint, T> action)
    {
        var flags = QueryDisplayFlags.OnlyActivePaths;
        if (CcdInterop.GetDisplayConfigBufferSizes(flags, out var numPaths, out var numModes) != 0)
            return default!;

        var paths = new DisplayConfigPathInfo[numPaths];
        var modes = new DisplayConfigModeInfo[numModes];
        if (CcdInterop.QueryDisplayConfig(flags, ref numPaths, paths, ref numModes, modes, IntPtr.Zero) != 0)
            return default!;

        foreach (var path in paths)
        {
            string name;
            try
            {
                name = CcdInterop.GetMonitorAdditionalInfo(path.targetInfo.adapterId, path.targetInfo.id).FriendlyName;
            }
            catch
            {
                continue;
            }

            if (string.Equals(name, friendlyName, StringComparison.Ordinal))
                return action(path.targetInfo.adapterId, path.targetInfo.id);
        }

        return default!;
    }
}
