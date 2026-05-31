namespace Multimon.Core.Abstractions;

/// <summary>
/// Queries and toggles HDR (advanced color) for connected monitors. Matching is by EDID
/// friendly name. Monitors that don't support HDR report unsupported and ignore toggles.
/// </summary>
public interface IDisplayHdrService
{
    bool IsSupported(string monitorFriendlyName);

    bool IsEnabled(string monitorFriendlyName);

    void SetEnabled(string monitorFriendlyName, bool enabled);
}
