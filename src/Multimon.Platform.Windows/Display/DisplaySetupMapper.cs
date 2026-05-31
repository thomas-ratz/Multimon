using Multimon.Core.Models;
using Multimon.Platform.Windows.Interop;

namespace Multimon.Platform.Windows.Display;

/// <summary>
/// Converts between the raw CCD interop structs and the clean <see cref="DisplaySetup"/>
/// domain DTO. This is the single point where interop types are translated; everything
/// above it works only with the domain model. Enum numeric values are identical on both
/// sides, so the casts are lossless.
/// </summary>
internal static class DisplaySetupMapper
{
    public static DisplaySetup ToDto(
        DisplayConfigPathInfo[] paths,
        DisplayConfigModeInfo[] modes,
        MonitorExtraInfo[] extras)
    {
        var setup = new DisplaySetup();

        foreach (var p in paths)
            setup.Paths.Add(ToDto(p));

        foreach (var m in modes)
            setup.Modes.Add(ToDto(m));

        foreach (var e in extras)
            setup.Monitors.Add(ToDto(e));

        return setup;
    }

    /// <summary>
    /// Materialises the interop arrays from a DTO. The monitor list is returned alongside
    /// (parallel to the modes) for the friendly-name matching fallback.
    /// </summary>
    public static (DisplayConfigPathInfo[] paths, DisplayConfigModeInfo[] modes, MonitorExtraInfo[] extras)
        FromDto(DisplaySetup setup)
    {
        var paths = new DisplayConfigPathInfo[setup.Paths.Count];
        for (var i = 0; i < setup.Paths.Count; i++)
            paths[i] = FromDto(setup.Paths[i]);

        var modes = new DisplayConfigModeInfo[setup.Modes.Count];
        for (var i = 0; i < setup.Modes.Count; i++)
            modes[i] = FromDto(setup.Modes[i]);

        var extras = new MonitorExtraInfo[setup.Monitors.Count];
        for (var i = 0; i < setup.Monitors.Count; i++)
            extras[i] = FromDto(setup.Monitors[i]);

        return (paths, modes, extras);
    }

    // ---- paths -------------------------------------------------------------

    private static DisplayPath ToDto(DisplayConfigPathInfo p) => new()
    {
        Flags = p.flags,
        Source = new PathSource
        {
            AdapterId = ToDto(p.sourceInfo.adapterId),
            Id = p.sourceInfo.id,
            ModeInfoIdx = p.sourceInfo.modeInfoIdx,
            StatusFlags = (uint)p.sourceInfo.statusFlags,
        },
        Target = new PathTarget
        {
            AdapterId = ToDto(p.targetInfo.adapterId),
            Id = p.targetInfo.id,
            ModeInfoIdx = p.targetInfo.modeInfoIdx,
            OutputTechnology = (DisplayVideoOutputTechnology)(uint)p.targetInfo.outputTechnology,
            Rotation = (DisplayRotation)(uint)p.targetInfo.rotation,
            Scaling = (DisplayScaling)(uint)p.targetInfo.scaling,
            RefreshRate = ToDto(p.targetInfo.refreshRate),
            ScanLineOrdering = (DisplayScanLineOrdering)(uint)p.targetInfo.scanLineOrdering,
            TargetAvailable = p.targetInfo.targetAvailable,
            StatusFlags = (uint)p.targetInfo.statusFlags,
        },
    };

    private static DisplayConfigPathInfo FromDto(DisplayPath p) => new()
    {
        flags = p.Flags,
        sourceInfo = new DisplayConfigPathSourceInfo
        {
            adapterId = FromDto(p.Source.AdapterId),
            id = p.Source.Id,
            modeInfoIdx = p.Source.ModeInfoIdx,
            statusFlags = (DisplayConfigSourceStatus)p.Source.StatusFlags,
        },
        targetInfo = new DisplayConfigPathTargetInfo
        {
            adapterId = FromDto(p.Target.AdapterId),
            id = p.Target.Id,
            modeInfoIdx = p.Target.ModeInfoIdx,
            outputTechnology = (DisplayConfigVideoOutputTechnology)(uint)p.Target.OutputTechnology,
            rotation = (DisplayConfigRotation)(uint)p.Target.Rotation,
            scaling = (DisplayConfigScaling)(uint)p.Target.Scaling,
            refreshRate = FromDto(p.Target.RefreshRate),
            scanLineOrdering = (DisplayConfigScanLineOrdering)(uint)p.Target.ScanLineOrdering,
            targetAvailable = p.Target.TargetAvailable,
            statusFlags = (DisplayConfigTargetStatus)p.Target.StatusFlags,
        },
    };

    // ---- modes -------------------------------------------------------------

    private static DisplayMode ToDto(DisplayConfigModeInfo m)
    {
        var isTarget = m.infoType == DisplayConfigModeInfoType.Target;
        return new DisplayMode
        {
            InfoType = (DisplayModeInfoType)(uint)m.infoType,
            Id = m.id,
            AdapterId = ToDto(m.adapterId),
            Target = isTarget
                ? new TargetMode { VideoSignal = ToDto(m.targetMode.targetVideoSignalInfo) }
                : null,
            Source = isTarget
                ? null
                : new SourceMode
                {
                    Width = m.sourceMode.width,
                    Height = m.sourceMode.height,
                    PixelFormat = (DisplayPixelFormat)(uint)m.sourceMode.pixelFormat,
                    PositionX = m.sourceMode.position.x,
                    PositionY = m.sourceMode.position.y,
                },
        };
    }

    private static DisplayConfigModeInfo FromDto(DisplayMode m)
    {
        var mode = new DisplayConfigModeInfo
        {
            infoType = (DisplayConfigModeInfoType)(uint)m.InfoType,
            id = m.Id,
            adapterId = FromDto(m.AdapterId),
        };

        if (m.InfoType == DisplayModeInfoType.Target && m.Target is not null)
        {
            mode.targetMode = new DisplayConfigTargetMode
            {
                targetVideoSignalInfo = FromDto(m.Target.VideoSignal),
            };
        }
        else if (m.Source is not null)
        {
            mode.sourceMode = new DisplayConfigSourceMode
            {
                width = m.Source.Width,
                height = m.Source.Height,
                pixelFormat = (DisplayConfigPixelFormat)(uint)m.Source.PixelFormat,
                position = new PointL { x = m.Source.PositionX, y = m.Source.PositionY },
            };
        }

        return mode;
    }

    private static VideoSignalInfo ToDto(DisplayConfigVideoSignalInfo v) => new()
    {
        PixelRate = v.pixelRate,
        HSyncFreq = ToDto(v.hSyncFreq),
        VSyncFreq = ToDto(v.vSyncFreq),
        ActiveSize = new Region2D { Cx = v.activeSize.cx, Cy = v.activeSize.cy },
        TotalSize = new Region2D { Cx = v.totalSize.cx, Cy = v.totalSize.cy },
        VideoStandard = (DisplayVideoSignalStandard)(uint)v.videoStandard,
        ScanLineOrdering = (DisplayScanLineOrdering)(uint)v.ScanLineOrdering,
    };

    private static DisplayConfigVideoSignalInfo FromDto(VideoSignalInfo v) => new()
    {
        pixelRate = v.PixelRate,
        hSyncFreq = FromDto(v.HSyncFreq),
        vSyncFreq = FromDto(v.VSyncFreq),
        activeSize = new DisplayConfig2DRegion { cx = v.ActiveSize.Cx, cy = v.ActiveSize.Cy },
        totalSize = new DisplayConfig2DRegion { cx = v.TotalSize.Cx, cy = v.TotalSize.Cy },
        videoStandard = (D3DkmdtVideoSignalStandard)(uint)v.VideoStandard,
        ScanLineOrdering = (DisplayConfigScanLineOrdering)(uint)v.ScanLineOrdering,
    };

    // ---- monitors & primitives --------------------------------------------

    private static MonitorInfo ToDto(MonitorExtraInfo e) => new()
    {
        Valid = e.Valid,
        ManufactureId = e.ManufactureId,
        ProductCodeId = e.ProductCodeId,
        DevicePath = e.DevicePath,
        FriendlyName = e.FriendlyName,
    };

    private static MonitorExtraInfo FromDto(MonitorInfo m) => new()
    {
        Valid = m.Valid,
        ManufactureId = m.ManufactureId,
        ProductCodeId = m.ProductCodeId,
        DevicePath = m.DevicePath,
        FriendlyName = m.FriendlyName,
    };

    private static Luid ToDto(LUID l) => new() { Low = l.LowPart, High = l.HighPart };

    private static LUID FromDto(Luid l) => new() { LowPart = l.Low, HighPart = l.High };

    private static Rational ToDto(DisplayConfigRational r) => new()
    {
        Numerator = r.numerator,
        Denominator = r.denominator,
    };

    private static DisplayConfigRational FromDto(Rational r) => new()
    {
        numerator = r.Numerator,
        denominator = r.Denominator,
    };
}
