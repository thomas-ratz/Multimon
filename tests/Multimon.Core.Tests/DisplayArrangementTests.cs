using Multimon.Core;
using Multimon.Core.Models;

namespace Multimon.Core.Tests;

public class DisplayArrangementTests
{
    [Fact]
    public void FromSetup_ProjectsMonitorsWithPositionSizeAndName()
    {
        var tiles = DisplayArrangement.FromSetup(TwoMonitorSetup());

        Assert.Equal(2, tiles.Count);

        var primary = tiles.Single(t => t.TargetId == 100);
        Assert.Equal("Mon A", primary.Name);
        Assert.Equal(0, primary.X);
        Assert.Equal(0, primary.Y);
        Assert.Equal(1920, primary.Width);
        Assert.True(primary.IsPrimary);

        var secondary = tiles.Single(t => t.TargetId == 200);
        Assert.Equal("Mon B", secondary.Name);
        Assert.Equal(1920, secondary.X);
        Assert.Equal(2560, secondary.Width);
        Assert.False(secondary.IsPrimary);
    }

    [Fact]
    public void WithPositions_WritesDraggedPositionsBack()
    {
        var setup = TwoMonitorSetup();
        var tiles = DisplayArrangement.FromSetup(setup);

        // Drag the secondary monitor to the left of the primary.
        tiles.Single(t => t.TargetId == 200).X = -2560;

        var updated = DisplayArrangement.WithPositions(setup, tiles);
        var roundTrip = DisplayArrangement.FromSetup(updated);

        Assert.Equal(-2560, roundTrip.Single(t => t.TargetId == 200).X);
        Assert.Equal(0, roundTrip.Single(t => t.TargetId == 100).X); // primary stays anchored
    }

    [Fact]
    public void RefreshRate_WritesBackToPathTarget()
    {
        var setup = TwoMonitorSetup();
        var tiles = DisplayArrangement.FromSetup(setup);
        tiles.Single(t => t.TargetId == 200).RefreshHz = 144;

        var updated = DisplayArrangement.WithPositions(setup, tiles);
        var reloaded = DisplayArrangement.FromSetup(updated);

        Assert.Equal(144, reloaded.Single(t => t.TargetId == 200).RefreshHz);
    }

    [Fact]
    public void Normalise_MovesPrimaryToOrigin()
    {
        var tiles = new List<MonitorTile>
        {
            new() { TargetId = 1, X = 100, Y = 100, Width = 1920, Height = 1080, IsPrimary = true },
            new() { TargetId = 2, X = 2020, Y = 100, Width = 1920, Height = 1080 },
        };

        var result = DisplayArrangement.Normalise(tiles);

        Assert.Equal((0, 0), (result[0].X, result[0].Y));
        Assert.Equal((1920, 0), (result[1].X, result[1].Y));
    }

    private static DisplaySetup TwoMonitorSetup() => new()
    {
        Paths =
        [
            new DisplayPath { Source = new PathSource { ModeInfoIdx = 1 }, Target = new PathTarget { Id = 100, ModeInfoIdx = 0 } },
            new DisplayPath { Source = new PathSource { ModeInfoIdx = 3 }, Target = new PathTarget { Id = 200, ModeInfoIdx = 2 } },
        ],
        Modes =
        [
            new DisplayMode { InfoType = DisplayModeInfoType.Target, Id = 100 },
            new DisplayMode { InfoType = DisplayModeInfoType.Source, Source = new SourceMode { Width = 1920, Height = 1080, PositionX = 0, PositionY = 0 } },
            new DisplayMode { InfoType = DisplayModeInfoType.Target, Id = 200 },
            new DisplayMode { InfoType = DisplayModeInfoType.Source, Source = new SourceMode { Width = 2560, Height = 1440, PositionX = 1920, PositionY = 0 } },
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
