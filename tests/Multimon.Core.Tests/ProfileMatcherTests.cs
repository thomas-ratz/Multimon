using Multimon.Core;
using Multimon.Core.Models;

namespace Multimon.Core.Tests;

public class ProfileMatcherTests
{
    [Fact]
    public void Matches_IdenticalLayout_True()
    {
        var a = Setup((100, 0, 0, 1920, 1080, true), (200, 1920, 0, 2560, 1440, true));
        var b = Setup((100, 0, 0, 1920, 1080, true), (200, 1920, 0, 2560, 1440, true));

        Assert.True(ProfileMatcher.Matches(a, b));
    }

    [Fact]
    public void Matches_SameRelativeLayoutDifferentOrigin_True()
    {
        // Both describe "primary, with a second panel to its right" — only the absolute
        // origin differs, which normalisation cancels out.
        var live = Setup((100, 0, 0, 1920, 1080, true), (200, 1920, 0, 2560, 1440, true));
        var profile = Setup((100, 100, 100, 1920, 1080, true), (200, 2020, 100, 2560, 1440, true));

        Assert.True(ProfileMatcher.Matches(live, profile));
    }

    [Fact]
    public void Matches_DifferentArrangement_False()
    {
        var live = Setup((100, 0, 0, 1920, 1080, true), (200, 1920, 0, 2560, 1440, true));
        var moved = Setup((100, 0, 0, 1920, 1080, true), (200, -2560, 0, 2560, 1440, true));

        Assert.False(ProfileMatcher.Matches(live, moved));
    }

    [Fact]
    public void Matches_IgnoresDisabledDisplays()
    {
        // The live config only has the two enabled panels; the profile additionally carries a
        // disabled third panel, which apply would drop. They should still match.
        var live = Setup((100, 0, 0, 1920, 1080, true), (200, 1920, 0, 2560, 1440, true));
        var profile = Setup(
            (100, 0, 0, 1920, 1080, true),
            (200, 1920, 0, 2560, 1440, true),
            (300, 4480, 0, 1920, 1080, false));

        Assert.True(ProfileMatcher.Matches(live, profile));
    }

    [Fact]
    public void FindActive_ReturnsMatchingProfileName()
    {
        var live = Setup((100, 0, 0, 1920, 1080, true));
        var profiles = new[]
        {
            new Profile { Name = "Other", Display = Setup((100, 0, 0, 1280, 720, true)) },
            new Profile { Name = "Gaming", Display = Setup((100, 0, 0, 1920, 1080, true)) },
        };

        Assert.Equal("Gaming", ProfileMatcher.FindActive(live, profiles));
    }

    [Fact]
    public void FindActive_NoMatch_ReturnsNull()
    {
        var live = Setup((100, 0, 0, 3840, 2160, true));
        var profiles = new[]
        {
            new Profile { Name = "Work", Display = Setup((100, 0, 0, 1920, 1080, true)) },
        };

        Assert.Null(ProfileMatcher.FindActive(live, profiles));
    }

    [Fact]
    public void FindActive_EmptyLiveConfig_ReturnsNull()
    {
        var live = new DisplaySetup();
        var profiles = new[]
        {
            new Profile { Name = "Work", Display = Setup((100, 0, 0, 1920, 1080, true)) },
        };

        Assert.Null(ProfileMatcher.FindActive(live, profiles));
    }

    /// <summary>
    /// Builds a setup from (targetId, x, y, width, height, enabled) tuples, mirroring the
    /// parallel target/source mode layout that the real capture produces.
    /// </summary>
    private static DisplaySetup Setup(params (uint Id, int X, int Y, int W, int H, bool Enabled)[] monitors)
    {
        var paths = new List<DisplayPath>();
        var modes = new List<DisplayMode>();
        var infos = new List<MonitorInfo>();

        for (var i = 0; i < monitors.Length; i++)
        {
            var m = monitors[i];
            var targetIdx = 2 * i;
            var sourceIdx = (2 * i) + 1;

            paths.Add(new DisplayPath
            {
                Source = new PathSource { ModeInfoIdx = (uint)sourceIdx },
                Target = new PathTarget { Id = m.Id, ModeInfoIdx = (uint)targetIdx },
                Enabled = m.Enabled,
            });
            modes.Add(new DisplayMode { InfoType = DisplayModeInfoType.Target, Id = m.Id });
            modes.Add(new DisplayMode
            {
                InfoType = DisplayModeInfoType.Source,
                Source = new SourceMode { Width = (uint)m.W, Height = (uint)m.H, PositionX = m.X, PositionY = m.Y },
            });
            infos.Add(new MonitorInfo { Valid = true, FriendlyName = $"Mon {m.Id}" });
            infos.Add(new MonitorInfo { Valid = false });
        }

        return new DisplaySetup { Paths = paths, Modes = modes, Monitors = infos };
    }
}
