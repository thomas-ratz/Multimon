using Multimon.Core.Models;
using Multimon.Platform.Windows.Display;

namespace Multimon.Core.Tests;

/// <summary>
/// Round-trips a representative setup through the interop structs and back, validating the
/// enum casts and the explicit-layout (target vs source) union handling.
/// </summary>
public class DisplaySetupMapperTests
{
    [Fact]
    public void RoundTrip_PreservesAllFields()
    {
        var original = Sample();

        var (paths, modes, extras) = DisplaySetupMapper.FromDto(original);
        var result = DisplaySetupMapper.ToDto(paths, modes, extras);

        // Path / target.
        var target = result.Paths[0].Target;
        Assert.Equal(DisplayVideoOutputTechnology.DisplayPortExternal, target.OutputTechnology);
        Assert.Equal(DisplayRotation.Rotate90, target.Rotation);
        Assert.Equal(DisplayScaling.Identity, target.Scaling);
        Assert.Equal(240u, target.RefreshRate.Numerator);
        Assert.Equal(256u, target.Id);
        Assert.True(target.TargetAvailable);
        Assert.Equal(7u, result.Paths[0].Source.AdapterId.Low);

        // Target mode (one arm of the union).
        var targetMode = result.Modes[0];
        Assert.Equal(DisplayModeInfoType.Target, targetMode.InfoType);
        Assert.NotNull(targetMode.Target);
        Assert.Null(targetMode.Source);
        Assert.Equal(2560u, targetMode.Target!.VideoSignal.ActiveSize.Cx);
        Assert.Equal(1440u, targetMode.Target.VideoSignal.ActiveSize.Cy);

        // Source mode (the other arm of the union).
        var sourceMode = result.Modes[1];
        Assert.Equal(DisplayModeInfoType.Source, sourceMode.InfoType);
        Assert.NotNull(sourceMode.Source);
        Assert.Null(sourceMode.Target);
        Assert.Equal(2560u, sourceMode.Source!.Width);
        Assert.Equal(DisplayPixelFormat.Bpp32, sourceMode.Source.PixelFormat);

        // Monitor identity.
        Assert.Equal("Dell U2720Q", result.Monitors[0].FriendlyName);
        Assert.True(result.Monitors[0].Valid);
        Assert.False(result.Monitors[1].Valid);
    }

    private static DisplaySetup Sample() => new()
    {
        Paths =
        [
            new DisplayPath
            {
                Flags = 1,
                Source = new PathSource { AdapterId = new Luid { Low = 7 }, Id = 0, ModeInfoIdx = 1, StatusFlags = 1 },
                Target = new PathTarget
                {
                    AdapterId = new Luid { Low = 7 },
                    Id = 256,
                    OutputTechnology = DisplayVideoOutputTechnology.DisplayPortExternal,
                    Rotation = DisplayRotation.Rotate90,
                    Scaling = DisplayScaling.Identity,
                    RefreshRate = new Rational { Numerator = 240, Denominator = 1 },
                    ScanLineOrdering = DisplayScanLineOrdering.Progressive,
                    TargetAvailable = true,
                    StatusFlags = 1,
                },
            },
        ],
        Modes =
        [
            new DisplayMode
            {
                InfoType = DisplayModeInfoType.Target,
                Id = 256,
                AdapterId = new Luid { Low = 7 },
                Target = new TargetMode
                {
                    VideoSignal = new VideoSignalInfo
                    {
                        PixelRate = 500_000_000,
                        ActiveSize = new Region2D { Cx = 2560, Cy = 1440 },
                        TotalSize = new Region2D { Cx = 2720, Cy = 1481 },
                        VideoStandard = DisplayVideoSignalStandard.Other,
                        ScanLineOrdering = DisplayScanLineOrdering.Progressive,
                    },
                },
            },
            new DisplayMode
            {
                InfoType = DisplayModeInfoType.Source,
                Id = 0,
                AdapterId = new Luid { Low = 7 },
                Source = new SourceMode
                {
                    Width = 2560,
                    Height = 1440,
                    PixelFormat = DisplayPixelFormat.Bpp32,
                    PositionX = 0,
                    PositionY = 0,
                },
            },
        ],
        Monitors =
        [
            new MonitorInfo { Valid = true, ManufactureId = 1234, ProductCodeId = 5678, FriendlyName = "Dell U2720Q", DevicePath = "\\\\.\\DISPLAY1" },
            new MonitorInfo { Valid = false },
        ],
    };
}
