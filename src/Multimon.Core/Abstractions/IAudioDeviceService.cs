using Multimon.Core.Models;

namespace Multimon.Core.Abstractions;

/// <summary>
/// Reads and switches the system's default audio output device. The Windows implementation
/// uses the Core Audio APIs; setting the default uses the (undocumented but widely-used)
/// IPolicyConfig interface.
/// </summary>
public interface IAudioDeviceService
{
    /// <summary>All active output (render) endpoints.</summary>
    IReadOnlyList<AudioDevice> GetOutputDevices();

    /// <summary>The current default output endpoint, or null if none.</summary>
    AudioDevice? GetDefaultOutput();

    /// <summary>Makes the endpoint with the given id the default output for all roles.</summary>
    void SetDefaultOutput(string deviceId);
}
