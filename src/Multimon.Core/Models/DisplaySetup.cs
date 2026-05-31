namespace Multimon.Core.Models;

/// <summary>
/// A clean, serializable snapshot of a complete monitor configuration. This is the
/// persistence-facing representation of the Windows CCD display config; the platform
/// layer maps it to/from the raw interop structs. The domain never sees interop types.
/// </summary>
public sealed class DisplaySetup
{
    public List<DisplayPath> Paths { get; init; } = [];
    public List<DisplayMode> Modes { get; init; } = [];
    public List<MonitorInfo> Monitors { get; init; } = [];
}

/// <summary>Locally-unique adapter identifier. Note: the low part drifts across reboots.</summary>
public sealed class Luid
{
    public uint Low { get; set; }
    public uint High { get; set; }
}

public sealed class DisplayPath
{
    public PathSource Source { get; init; } = new();
    public PathTarget Target { get; init; } = new();
    public uint Flags { get; init; }

    /// <summary>
    /// Whether this display is on in the profile. False means the profile turns it off:
    /// the display is excluded from the configuration applied to Windows. Not a CCD field
    /// (Multimon-only); defaults to true so captured/legacy profiles keep every display on.
    /// </summary>
    public bool Enabled { get; init; } = true;

    /// <summary>
    /// Desired HDR state for this display: null leaves it untouched, true/false turns HDR
    /// on/off when the profile applies. Multimon-only; applied separately from the CCD config.
    /// </summary>
    public bool? HdrEnabled { get; init; }
}

public sealed class PathSource
{
    public Luid AdapterId { get; init; } = new();
    public uint Id { get; init; }
    public uint ModeInfoIdx { get; init; }
    public uint StatusFlags { get; init; }
}

public sealed class PathTarget
{
    public Luid AdapterId { get; init; } = new();
    public uint Id { get; init; }
    public uint ModeInfoIdx { get; init; }
    public DisplayVideoOutputTechnology OutputTechnology { get; init; }
    public DisplayRotation Rotation { get; init; }
    public DisplayScaling Scaling { get; init; }
    public Rational RefreshRate { get; init; } = new();
    public DisplayScanLineOrdering ScanLineOrdering { get; init; }
    public bool TargetAvailable { get; init; }
    public uint StatusFlags { get; init; }
}

public sealed class DisplayMode
{
    public DisplayModeInfoType InfoType { get; init; }
    public uint Id { get; init; }
    public Luid AdapterId { get; init; } = new();

    /// <summary>Set when <see cref="InfoType"/> is <see cref="DisplayModeInfoType.Target"/>.</summary>
    public TargetMode? Target { get; init; }

    /// <summary>Set when <see cref="InfoType"/> is <see cref="DisplayModeInfoType.Source"/>.</summary>
    public SourceMode? Source { get; init; }
}

public sealed class TargetMode
{
    public VideoSignalInfo VideoSignal { get; init; } = new();
}

public sealed class VideoSignalInfo
{
    public long PixelRate { get; init; }
    public Rational HSyncFreq { get; init; } = new();
    public Rational VSyncFreq { get; init; } = new();
    public Region2D ActiveSize { get; init; } = new();
    public Region2D TotalSize { get; init; } = new();
    public DisplayVideoSignalStandard VideoStandard { get; init; }
    public DisplayScanLineOrdering ScanLineOrdering { get; init; }
}

public sealed class SourceMode
{
    public uint Width { get; init; }
    public uint Height { get; init; }
    public DisplayPixelFormat PixelFormat { get; init; }
    public int PositionX { get; init; }
    public int PositionY { get; init; }
}

public sealed class Rational
{
    public uint Numerator { get; init; }
    public uint Denominator { get; init; }
}

public sealed class Region2D
{
    public uint Cx { get; init; }
    public uint Cy { get; init; }
}

/// <summary>
/// Stable monitor identity captured from EDID, used to re-match displays when adapter
/// IDs drift. Parallel to the mode list (one entry per target mode where available).
/// </summary>
public sealed class MonitorInfo
{
    public bool Valid { get; init; }
    public ushort ManufactureId { get; init; }
    public ushort ProductCodeId { get; init; }
    public string? DevicePath { get; init; }
    public string? FriendlyName { get; init; }
}
