using System.Runtime.InteropServices;
using Multimon.Core.Abstractions;
using Multimon.Core.Models;

namespace Multimon.Platform.Windows.Audio;

/// <summary>
/// Windows implementation of <see cref="IAudioDeviceService"/> over the Core Audio APIs.
/// Enumeration and default-query use documented MMDevice interfaces; switching the default
/// uses IPolicyConfig (undocumented, but the standard approach used by audio-switch tools).
/// </summary>
public sealed class WindowsAudioDeviceService : IAudioDeviceService
{
    public IReadOnlyList<AudioDevice> GetOutputDevices()
    {
        var enumerator = CreateEnumerator();
        try
        {
            var defaultId = GetDefaultId(enumerator);

            var devices = new List<AudioDevice>();
            if (enumerator.EnumAudioEndpoints(EDataFlow.Render, CoreAudio.DeviceStateSelectable, out var collection) != 0)
                return devices;

            try
            {
                collection.GetCount(out var count);
                for (var i = 0; i < count; i++)
                {
                    if (collection.Item(i, out var device) != 0)
                        continue;
                    try
                    {
                        device.GetId(out var id);
                        var active = device.GetState(out var state) == 0 && (state & CoreAudio.DeviceStateActive) != 0;
                        devices.Add(new AudioDevice
                        {
                            Id = id,
                            Name = GetFriendlyName(device) ?? id,
                            IsDefault = id == defaultId,
                            IsActive = active,
                        });
                    }
                    finally
                    {
                        Marshal.ReleaseComObject(device);
                    }
                }
            }
            finally
            {
                Marshal.ReleaseComObject(collection);
            }

            // Live devices first, off ones at the bottom.
            return devices
                .OrderByDescending(d => d.IsActive)
                .ThenBy(d => d.Name, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }
        finally
        {
            Marshal.ReleaseComObject(enumerator);
        }
    }

    public AudioDevice? GetDefaultOutput()
    {
        var enumerator = CreateEnumerator();
        try
        {
            if (enumerator.GetDefaultAudioEndpoint(EDataFlow.Render, ERole.Multimedia, out var device) != 0)
                return null;
            try
            {
                device.GetId(out var id);
                return new AudioDevice { Id = id, Name = GetFriendlyName(device) ?? id, IsDefault = true };
            }
            finally
            {
                Marshal.ReleaseComObject(device);
            }
        }
        finally
        {
            Marshal.ReleaseComObject(enumerator);
        }
    }

    public void SetDefaultOutput(string deviceId)
    {
        var config = (IPolicyConfig)new PolicyConfigClientComObject();
        try
        {
            // Set every role so nothing keeps using the previous device.
            config.SetDefaultEndpoint(deviceId, ERole.Console);
            config.SetDefaultEndpoint(deviceId, ERole.Multimedia);
            config.SetDefaultEndpoint(deviceId, ERole.Communications);
        }
        finally
        {
            Marshal.ReleaseComObject(config);
        }
    }

    private static IMMDeviceEnumerator CreateEnumerator() =>
        (IMMDeviceEnumerator)new MMDeviceEnumeratorComObject();

    private static string? GetDefaultId(IMMDeviceEnumerator enumerator)
    {
        if (enumerator.GetDefaultAudioEndpoint(EDataFlow.Render, ERole.Multimedia, out var device) != 0)
            return null;
        try
        {
            device.GetId(out var id);
            return id;
        }
        finally
        {
            Marshal.ReleaseComObject(device);
        }
    }

    private static string? GetFriendlyName(IMMDevice device)
    {
        if (device.OpenPropertyStore(CoreAudio.StgmRead, out var store) != 0)
            return null;
        try
        {
            var key = CoreAudio.PkeyDeviceFriendlyName;
            if (store.GetValue(ref key, out var value) != 0)
                return null;
            try
            {
                return value.AsString();
            }
            finally
            {
                CoreAudio.PropVariantClear(ref value);
            }
        }
        finally
        {
            Marshal.ReleaseComObject(store);
        }
    }
}
