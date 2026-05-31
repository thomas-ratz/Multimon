using System.Runtime.InteropServices;
using Multimon.Core.Abstractions;
using Multimon.Core.Models;
using Multimon.Platform.Windows.Interop;

namespace Multimon.Platform.Windows.Display;

/// <summary>
/// Enumerates supported resolutions for connected monitors. Maps a monitor's EDID friendly
/// name to its GDI device name via the live display config, then walks its mode list with
/// EnumDisplaySettings.
/// </summary>
public sealed class WindowsDisplayModeService : IDisplayModeService
{
    public IReadOnlyList<ScreenMode> GetSupportedModes(string monitorFriendlyName)
    {
        var gdiName = ResolveGdiDeviceName(monitorFriendlyName);
        if (gdiName is null)
            return [];

        var seen = new HashSet<ScreenMode>();
        for (var i = 0; ; i++)
        {
            var dm = new DEVMODE { dmSize = (ushort)Marshal.SizeOf<DEVMODE>() };
            if (!EnumDisplaySettingsW(gdiName, i, ref dm))
                break;
            if (dm.dmPelsWidth > 0 && dm.dmPelsHeight > 0)
                seen.Add(new ScreenMode((int)dm.dmPelsWidth, (int)dm.dmPelsHeight, (int)dm.dmDisplayFrequency));
        }

        return seen
            .OrderByDescending(m => (long)m.Width * m.Height)
            .ThenByDescending(m => m.Width)
            .ThenByDescending(m => m.RefreshHz)
            .ToList();
    }

    private static string? ResolveGdiDeviceName(string friendlyName)
    {
        var flags = QueryDisplayFlags.OnlyActivePaths;
        if (CcdInterop.GetDisplayConfigBufferSizes(flags, out var numPaths, out var numModes) != 0)
            return null;

        var paths = new DisplayConfigPathInfo[numPaths];
        var modes = new DisplayConfigModeInfo[numModes];
        if (CcdInterop.QueryDisplayConfig(flags, ref numPaths, paths, ref numModes, modes, IntPtr.Zero) != 0)
            return null;

        foreach (var path in paths)
        {
            string friendly;
            try
            {
                friendly = CcdInterop.GetMonitorAdditionalInfo(path.targetInfo.adapterId, path.targetInfo.id).FriendlyName;
            }
            catch
            {
                continue;
            }

            if (string.Equals(friendly, friendlyName, StringComparison.Ordinal))
                return CcdInterop.GetSourceGdiDeviceName(path.sourceInfo.adapterId, path.sourceInfo.id);
        }

        return null;
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool EnumDisplaySettingsW(string lpszDeviceName, int iModeNum, ref DEVMODE lpDevMode);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct DEVMODE
    {
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string dmDeviceName;
        public ushort dmSpecVersion;
        public ushort dmDriverVersion;
        public ushort dmSize;
        public ushort dmDriverExtra;
        public uint dmFields;
        public int dmPositionX;
        public int dmPositionY;
        public uint dmDisplayOrientation;
        public uint dmDisplayFixedOutput;
        public short dmColor;
        public short dmDuplex;
        public short dmYResolution;
        public short dmTTOption;
        public short dmCollate;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string dmFormName;
        public ushort dmLogPixels;
        public uint dmBitsPerPel;
        public uint dmPelsWidth;
        public uint dmPelsHeight;
        public uint dmDisplayFlags;
        public uint dmDisplayFrequency;
        public uint dmICMMethod;
        public uint dmICMIntent;
        public uint dmMediaType;
        public uint dmDitherType;
        public uint dmReserved1;
        public uint dmReserved2;
        public uint dmPanningWidth;
        public uint dmPanningHeight;
    }
}
