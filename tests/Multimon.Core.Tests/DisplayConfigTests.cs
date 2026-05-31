using Multimon.Core;
using Multimon.Core.Models;

namespace Multimon.Core.Tests;

public class DisplayConfigTests
{
    [Fact]
    public void ActiveSubset_DropsDisabledDisplays_AndReindexesModes()
    {
        var setup = TwoDisplays(secondEnabled: false);

        var subset = DisplayConfig.ActiveSubset(setup);

        // Only the enabled display remains.
        Assert.Single(subset.Paths);
        Assert.Equal(100u, subset.Paths[0].Target.Id);

        // Its modes were carried over and re-indexed from 0, parallel monitors preserved.
        // (Source is remapped before target, so source -> 0, target -> 1.)
        Assert.Equal(2, subset.Modes.Count);
        Assert.Equal(2, subset.Monitors.Count);
        Assert.Equal(0u, subset.Paths[0].Source.ModeInfoIdx);
        Assert.Equal(1u, subset.Paths[0].Target.ModeInfoIdx);
        Assert.Equal("Mon A", subset.Monitors[(int)subset.Paths[0].Target.ModeInfoIdx].FriendlyName);
    }

    [Fact]
    public void ActiveSubset_AllEnabled_KeepsEveryDisplay()
    {
        var subset = DisplayConfig.ActiveSubset(TwoDisplays(secondEnabled: true));

        Assert.Equal(2, subset.Paths.Count);
        Assert.Equal(4, subset.Modes.Count);
    }

    [Fact]
    public void ActiveSubset_ReindexedModesStillResolveToCorrectMonitor()
    {
        // Disable the FIRST display; the survivor's indices must point at its own modes.
        var setup = TwoDisplays(secondEnabled: true);
        setup.Paths[0] = Disable(setup.Paths[0]);

        var subset = DisplayConfig.ActiveSubset(setup);

        Assert.Single(subset.Paths);
        Assert.Equal(200u, subset.Paths[0].Target.Id);
        var source = subset.Modes[(int)subset.Paths[0].Source.ModeInfoIdx].Source;
        Assert.NotNull(source);
        Assert.Equal(2560u, source!.Width);
    }

    [Fact]
    public void EnabledFlag_SurvivesArrangementRoundTrip()
    {
        var setup = TwoDisplays(secondEnabled: true);
        var tiles = DisplayArrangement.FromSetup(setup);
        tiles.Single(t => t.TargetId == 200).Enabled = false;

        var updated = DisplayArrangement.WithPositions(setup, tiles);
        var reloaded = DisplayArrangement.FromSetup(updated);

        Assert.False(reloaded.Single(t => t.TargetId == 200).Enabled);
        Assert.True(reloaded.Single(t => t.TargetId == 100).Enabled);
    }

    private static DisplayPath Disable(DisplayPath p) =>
        new() { Source = p.Source, Target = p.Target, Flags = p.Flags, Enabled = false };

    private static DisplaySetup TwoDisplays(bool secondEnabled) => new()
    {
        Paths =
        [
            new DisplayPath { Source = new PathSource { ModeInfoIdx = 1 }, Target = new PathTarget { Id = 100, ModeInfoIdx = 0 } },
            new DisplayPath { Source = new PathSource { ModeInfoIdx = 3 }, Target = new PathTarget { Id = 200, ModeInfoIdx = 2 }, Enabled = secondEnabled },
        ],
        Modes =
        [
            new DisplayMode { InfoType = DisplayModeInfoType.Target, Id = 100 },
            new DisplayMode { InfoType = DisplayModeInfoType.Source, Source = new SourceMode { Width = 1920, Height = 1080 } },
            new DisplayMode { InfoType = DisplayModeInfoType.Target, Id = 200 },
            new DisplayMode { InfoType = DisplayModeInfoType.Source, Source = new SourceMode { Width = 2560, Height = 1440, PositionX = 1920 } },
        ],
        Monitors =
        [
            new MonitorInfo { Valid = true, FriendlyName = "Mon A" },
            new MonitorInfo { Valid = false },
            new MonitorInfo { Valid = true, FriendlyName = "Mon B" },
            new MonitorInfo { Valid = false },
        ],
    };
}
