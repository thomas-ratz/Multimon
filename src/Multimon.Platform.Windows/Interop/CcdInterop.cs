/* This Source Code Form is subject to the terms of the Mozilla Public
 * License, v. 2.0. If a copy of the MPL was not distributed with this
 * file, You can obtain one at http://mozilla.org/MPL/2.0/.
 *
 * This file wraps the Windows "Connecting and Configuring Displays" (CCD) Win32 API.
 * It is ported from the MonitorSwitcher project and remains under the MPL 2.0.
 *   Original CCD wrapper author: Erti-Chris Eelmaa (easter199 at hotmail dot com)
 *   Modifications: Martin Krämer (martinkraemer84 at gmail dot com)
 *   Ported to Multimon (structure/naming only; ABI unchanged).
 */

#nullable disable

using System.ComponentModel;
using System.Runtime.InteropServices;

namespace Multimon.Platform.Windows.Interop;

[StructLayout(LayoutKind.Sequential)]
internal struct LUID
{
    public uint LowPart;
    public uint HighPart;
}

[Flags]
internal enum DisplayConfigVideoOutputTechnology : uint
{
    Other = 0xFFFFFFFF,
    Hd15 = 0,
    Svideo = 1,
    CompositeVideo = 2,
    ComponentVideo = 3,
    Dvi = 4,
    Hdmi = 5,
    Lvds = 6,
    DJpn = 8,
    Sdi = 9,
    DisplayportExternal = 10,
    DisplayportEmbedded = 11,
    UdiExternal = 12,
    UdiEmbedded = 13,
    Sdtvdongle = 14,
    Miracast = 15,
    IndirectWired = 16,
    IndirectVirtual = 17,
    Internal = 0x80000000,
    ForceUint32 = 0xFFFFFFFF,
}

[Flags]
internal enum SdcFlags : uint
{
    Zero = 0,
    TopologyInternal = 0x00000001,
    TopologyClone = 0x00000002,
    TopologyExtend = 0x00000004,
    TopologyExternal = 0x00000008,
    TopologySupplied = 0x00000010,
    UseSuppliedDisplayConfig = 0x00000020,
    Validate = 0x00000040,
    Apply = 0x00000080,
    NoOptimization = 0x00000100,
    SaveToDatabase = 0x00000200,
    AllowChanges = 0x00000400,
    PathPersistIfRequired = 0x00000800,
    ForceModeEnumeration = 0x00001000,
    AllowPathOrderChanges = 0x00002000,
    VirtualModeAware = 0x00008000,
    UseDatabaseCurrent = TopologyInternal | TopologyClone | TopologyExtend | TopologyExternal,
}

[Flags]
internal enum DisplayConfigSourceStatus
{
    Zero = 0x0,
    InUse = 0x00000001,
}

[Flags]
internal enum DisplayConfigTargetStatus : uint
{
    Zero = 0x0,
    InUse = 0x00000001,
    Forcible = 0x00000002,
    ForcedAvailabilityBoot = 0x00000004,
    ForcedAvailabilityPath = 0x00000008,
    ForcedAvailabilitySystem = 0x00000010,
    IsHmd = 0x00000020,
}

[Flags]
internal enum DisplayConfigRotation : uint
{
    Zero = 0x0,
    Identity = 1,
    Rotate90 = 2,
    Rotate180 = 3,
    Rotate270 = 4,
    ForceUint32 = 0xFFFFFFFF,
}

[Flags]
internal enum DisplayConfigPixelFormat : uint
{
    Zero = 0x0,
    Pixelformat8Bpp = 1,
    Pixelformat16Bpp = 2,
    Pixelformat24Bpp = 3,
    Pixelformat32Bpp = 4,
    PixelformatNongdi = 5,
    PixelformatForceUint32 = 0xffffffff,
}

[Flags]
internal enum DisplayConfigScaling : uint
{
    Zero = 0x0,
    Identity = 1,
    Centered = 2,
    Stretched = 3,
    Aspectratiocenteredmax = 4,
    Custom = 5,
    Preferred = 128,
    ForceUint32 = 0xFFFFFFFF,
}

[StructLayout(LayoutKind.Sequential)]
internal struct DisplayConfigRational
{
    public uint numerator;
    public uint denominator;
}

[Flags]
internal enum DisplayConfigScanLineOrdering : uint
{
    Unspecified = 0,
    Progressive = 1,
    Interlaced = 2,
    InterlacedUpperfieldfirst = Interlaced,
    InterlacedLowerfieldfirst = 3,
    ForceUint32 = 0xFFFFFFFF,
}

[StructLayout(LayoutKind.Sequential)]
internal struct DisplayConfigPathInfo
{
    public DisplayConfigPathSourceInfo sourceInfo;
    public DisplayConfigPathTargetInfo targetInfo;
    public uint flags;
}

[Flags]
internal enum DisplayConfigModeInfoType : uint
{
    Zero = 0,
    Source = 1,
    Target = 2,
    DesktopImage = 3,
    ForceUint32 = 0xFFFFFFFF,
}

[StructLayout(LayoutKind.Explicit)]
internal struct DisplayConfigModeInfo
{
    [FieldOffset(0)]
    public DisplayConfigModeInfoType infoType;

    [FieldOffset(4)]
    public uint id;

    [FieldOffset(8)]
    public LUID adapterId;

    [FieldOffset(16)]
    public DisplayConfigTargetMode targetMode;

    [FieldOffset(16)]
    public DisplayConfigSourceMode sourceMode;
}

[StructLayout(LayoutKind.Sequential)]
internal struct DisplayConfig2DRegion
{
    public uint cx;
    public uint cy;
}

internal enum D3DkmdtVideoSignalStandard : uint
{
    Uninitialized = 0,
    VesaDmt = 1,
    VesaGtf = 2,
    VesaCvt = 3,
    Ibm = 4,
    Apple = 5,
    NtscM = 6,
    NtscJ = 7,
    Ntsc443 = 8,
    PalB = 9,
    PalB1 = 10,
    PalG = 11,
    PalH = 12,
    PalI = 13,
    PalD = 14,
    PalN = 15,
    PalNc = 16,
    SecamB = 17,
    SecamD = 18,
    SecamG = 19,
    SecamH = 20,
    SecamK = 21,
    SecamK1 = 22,
    SecamL = 23,
    SecamL1 = 24,
    Eia861 = 25,
    Eia861A = 26,
    Eia861B = 27,
    PalK = 28,
    PalK1 = 29,
    PalL = 30,
    PalM = 31,
    Other = 255,
    USB = 65791,
}

[StructLayout(LayoutKind.Sequential)]
internal struct DisplayConfigVideoSignalInfo
{
    public long pixelRate;
    public DisplayConfigRational hSyncFreq;
    public DisplayConfigRational vSyncFreq;
    public DisplayConfig2DRegion activeSize;
    public DisplayConfig2DRegion totalSize;
    public D3DkmdtVideoSignalStandard videoStandard;
    public DisplayConfigScanLineOrdering ScanLineOrdering;
}

[StructLayout(LayoutKind.Sequential)]
internal struct DisplayConfigTargetMode
{
    public DisplayConfigVideoSignalInfo targetVideoSignalInfo;
}

[StructLayout(LayoutKind.Sequential)]
internal struct PointL
{
    public int x;
    public int y;
}

[StructLayout(LayoutKind.Sequential)]
internal struct DisplayConfigSourceMode
{
    public uint width;
    public uint height;
    public DisplayConfigPixelFormat pixelFormat;
    public PointL position;
}

[StructLayout(LayoutKind.Sequential)]
internal struct DisplayConfigPathSourceInfo
{
    public LUID adapterId;
    public uint id;
    public uint modeInfoIdx;
    public DisplayConfigSourceStatus statusFlags;
}

[StructLayout(LayoutKind.Sequential)]
internal struct DisplayConfigPathTargetInfo
{
    public LUID adapterId;
    public uint id;
    public uint modeInfoIdx;
    public DisplayConfigVideoOutputTechnology outputTechnology;
    public DisplayConfigRotation rotation;
    public DisplayConfigScaling scaling;
    public DisplayConfigRational refreshRate;
    public DisplayConfigScanLineOrdering scanLineOrdering;
    public bool targetAvailable;
    public DisplayConfigTargetStatus statusFlags;
}

[Flags]
internal enum QueryDisplayFlags : uint
{
    Zero = 0x0,
    AllPaths = 0x00000001,
    OnlyActivePaths = 0x00000002,
    DatabaseCurrent = 0x00000004,
    VirtualModeAware = 0x00000010,
    IncludeHMD = 0x00000020,
}

internal enum DisplayConfigDeviceInfoType : uint
{
    GetSourceName = 1,
    GetTargetName = 2,
    GetTargetPreferredMode = 3,
    GetAdapterName = 4,
    SetTargetPersistence = 5,
    GetTargetBaseType = 6,
    GetSupportVirtualResolution = 7,
    SetSupportVirtualResolution = 8,
    AdvancedColorInfo = 9,
    AdvancedColorState = 10,
    SDRWhiteLevel = 11,
    ForceUint32 = 0xFFFFFFFF,
}

[StructLayout(LayoutKind.Sequential)]
internal struct DisplayConfigTargetDeviceNameFlags
{
    public uint value;
}

[StructLayout(LayoutKind.Sequential)]
internal struct DisplayConfigDeviceInfoHeader
{
    public DisplayConfigDeviceInfoType type;
    public uint size;
    public LUID adapterId;
    public uint id;
}

[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
internal struct DisplayConfigTargetDeviceName
{
    public DisplayConfigDeviceInfoHeader header;
    public DisplayConfigTargetDeviceNameFlags flags;
    public DisplayConfigVideoOutputTechnology outputTechnology;
    public ushort edidManufactureId;
    public ushort edidProductCodeId;
    public uint connectorInstance;

    [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)]
    public string monitorFriendlyDeviceName;

    [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
    public string monitorDevicePath;
}

[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
internal struct DisplayConfigSourceDeviceName
{
    public DisplayConfigDeviceInfoHeader header;

    [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
    public string viewGdiDeviceName;
}

[StructLayout(LayoutKind.Sequential)]
internal struct DisplayConfigTargetPreferredMode
{
    public DisplayConfigDeviceInfoHeader header;
    public uint width;
    public uint height;
    public DisplayConfigTargetMode targetMode;
}

[StructLayout(LayoutKind.Sequential)]
internal struct DisplayConfigGetAdvancedColorInfo
{
    public DisplayConfigDeviceInfoHeader header;
    public uint value;              // bit0 supported, bit1 enabled, bit2 wideColorEnforced, bit3 forceDisabled
    public uint colorEncoding;
    public uint bitsPerColorChannel;
}

[StructLayout(LayoutKind.Sequential)]
internal struct DisplayConfigSetAdvancedColorState
{
    public DisplayConfigDeviceInfoHeader header;
    public uint value;              // bit0 enableAdvancedColor
}

/// <summary>Plain result of an EDID device-name query; carries the stable monitor identity.</summary>
internal struct MonitorExtraInfo
{
    public bool Valid;
    public ushort ManufactureId;
    public ushort ProductCodeId;
    public string DevicePath;
    public string FriendlyName;
}

/// <summary>Native CCD entry points plus thin helpers over them.</summary>
internal static class CcdInterop
{
    public const int ERROR_SUCCESS = 0;

    [DllImport("user32.dll")]
    public static extern int SetDisplayConfig(
        uint numPathArrayElements,
        [In] DisplayConfigPathInfo[] pathArray,
        uint numModeInfoArrayElements,
        [In] DisplayConfigModeInfo[] modeInfoArray,
        SdcFlags flags);

    [DllImport("user32.dll")]
    public static extern int QueryDisplayConfig(
        QueryDisplayFlags flags,
        ref uint numPathArrayElements,
        [Out] DisplayConfigPathInfo[] pathInfoArray,
        ref uint modeInfoArrayElements,
        [Out] DisplayConfigModeInfo[] modeInfoArray,
        IntPtr currentTopologyId);

    [DllImport("user32.dll")]
    public static extern int GetDisplayConfigBufferSizes(
        QueryDisplayFlags flags,
        out uint numPathArrayElements,
        out uint numModeInfoArrayElements);

    [DllImport("user32.dll")]
    public static extern int DisplayConfigGetDeviceInfo(ref DisplayConfigTargetDeviceName deviceName);

    [DllImport("user32.dll")]
    public static extern int DisplayConfigGetDeviceInfo(ref DisplayConfigSourceDeviceName deviceName);

    [DllImport("user32.dll")]
    public static extern int DisplayConfigGetDeviceInfo(ref DisplayConfigGetAdvancedColorInfo info);

    [DllImport("user32.dll")]
    public static extern int DisplayConfigGetDeviceInfo(ref DisplayConfigTargetPreferredMode mode);

    [DllImport("user32.dll")]
    public static extern int DisplayConfigSetDeviceInfo(ref DisplayConfigSetAdvancedColorState state);

    /// <summary>Queries whether HDR (advanced color) is supported and currently enabled for a target.</summary>
    public static (bool Supported, bool Enabled) GetAdvancedColor(LUID adapterId, uint targetId)
    {
        var info = new DisplayConfigGetAdvancedColorInfo
        {
            header =
            {
                size = (uint)Marshal.SizeOf<DisplayConfigGetAdvancedColorInfo>(),
                adapterId = adapterId,
                id = targetId,
                type = DisplayConfigDeviceInfoType.AdvancedColorInfo,
            },
        };
        if (DisplayConfigGetDeviceInfo(ref info) != ERROR_SUCCESS)
            return (false, false);
        return ((info.value & 0x1) != 0, (info.value & 0x2) != 0);
    }

    /// <summary>Turns HDR (advanced color) on or off for a target.</summary>
    public static bool SetAdvancedColor(LUID adapterId, uint targetId, bool enable)
    {
        var state = new DisplayConfigSetAdvancedColorState
        {
            header =
            {
                size = (uint)Marshal.SizeOf<DisplayConfigSetAdvancedColorState>(),
                adapterId = adapterId,
                id = targetId,
                type = DisplayConfigDeviceInfoType.AdvancedColorState,
            },
            value = enable ? 1u : 0u,
        };
        return DisplayConfigSetDeviceInfo(ref state) == ERROR_SUCCESS;
    }

    /// <summary>
    /// Queries a target's preferred (native) mode. Returns null when no monitor is attached to
    /// the output, which is how we tell a genuinely-connected-but-off display from an empty port.
    /// </summary>
    public static (uint Width, uint Height, DisplayConfigVideoSignalInfo Signal)? GetTargetPreferredMode(
        LUID adapterId, uint targetId)
    {
        var mode = new DisplayConfigTargetPreferredMode
        {
            header =
            {
                size = (uint)Marshal.SizeOf<DisplayConfigTargetPreferredMode>(),
                adapterId = adapterId,
                id = targetId,
                type = DisplayConfigDeviceInfoType.GetTargetPreferredMode,
            },
        };
        if (DisplayConfigGetDeviceInfo(ref mode) != ERROR_SUCCESS)
            return null;
        return (mode.width, mode.height, mode.targetMode.targetVideoSignalInfo);
    }

    /// <summary>Resolves the GDI device name (e.g. \\.\DISPLAY1) for a source, or null.</summary>
    public static string GetSourceGdiDeviceName(LUID adapterId, uint sourceId)
    {
        var name = new DisplayConfigSourceDeviceName
        {
            header =
            {
                size = (uint)Marshal.SizeOf<DisplayConfigSourceDeviceName>(),
                adapterId = adapterId,
                id = sourceId,
                type = DisplayConfigDeviceInfoType.GetSourceName,
            },
        };
        return DisplayConfigGetDeviceInfo(ref name) == ERROR_SUCCESS ? name.viewGdiDeviceName : null;
    }

    /// <summary>Queries the stable EDID identity (friendly name, device path, ids) for a target.</summary>
    public static MonitorExtraInfo GetMonitorAdditionalInfo(LUID adapterId, uint targetId)
    {
        var deviceName = new DisplayConfigTargetDeviceName
        {
            header =
            {
                size = (uint)Marshal.SizeOf(typeof(DisplayConfigTargetDeviceName)),
                adapterId = adapterId,
                id = targetId,
                type = DisplayConfigDeviceInfoType.GetTargetName,
            },
        };

        var error = DisplayConfigGetDeviceInfo(ref deviceName);
        if (error != ERROR_SUCCESS)
            throw new Win32Exception(error);

        return new MonitorExtraInfo
        {
            Valid = true,
            ManufactureId = deviceName.edidManufactureId,
            ProductCodeId = deviceName.edidProductCodeId,
            DevicePath = deviceName.monitorDevicePath,
            FriendlyName = deviceName.monitorFriendlyDeviceName,
        };
    }
}
