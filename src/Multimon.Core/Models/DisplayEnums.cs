namespace Multimon.Core.Models;

// These enums mirror the Windows CCD (Connecting and Configuring Displays) API
// vocabulary, but live in the domain as plain persistence types with no interop
// dependency. The platform mapper casts between these and the interop enums; the
// numeric values are kept identical so the cast is lossless.

public enum DisplayModeInfoType : uint
{
    Zero = 0,
    Source = 1,
    Target = 2,
    DesktopImage = 3,
}

public enum DisplayVideoOutputTechnology : uint
{
    Other = 0xFFFFFFFF,
    Hd15 = 0,
    SVideo = 1,
    CompositeVideo = 2,
    ComponentVideo = 3,
    Dvi = 4,
    Hdmi = 5,
    Lvds = 6,
    DJpn = 8,
    Sdi = 9,
    DisplayPortExternal = 10,
    DisplayPortEmbedded = 11,
    UdiExternal = 12,
    UdiEmbedded = 13,
    SdtvDongle = 14,
    Miracast = 15,
    IndirectWired = 16,
    IndirectVirtual = 17,
    Internal = 0x80000000,
}

public enum DisplayRotation : uint
{
    Identity = 1,
    Rotate90 = 2,
    Rotate180 = 3,
    Rotate270 = 4,
}

public enum DisplayScaling : uint
{
    Identity = 1,
    Centered = 2,
    Stretched = 3,
    AspectRatioCenteredMax = 4,
    Custom = 5,
    Preferred = 128,
}

public enum DisplayPixelFormat : uint
{
    Bpp8 = 1,
    Bpp16 = 2,
    Bpp24 = 3,
    Bpp32 = 4,
    NonGdi = 5,
}

public enum DisplayScanLineOrdering : uint
{
    Unspecified = 0,
    Progressive = 1,
    Interlaced = 2,
    InterlacedLowerFieldFirst = 3,
}

public enum DisplayVideoSignalStandard : uint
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
    Usb = 65791,
}
