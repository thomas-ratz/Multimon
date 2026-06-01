/* Portions of this file (the capture and adapter-id matching logic) are ported from the
 * MonitorSwitcher project and are subject to the Mozilla Public License, v. 2.0.
 * Original author: Martin Krämer (martinkraemer84 at gmail dot com). See CcdInterop.cs.
 */

using Multimon.Core;
using Multimon.Core.Abstractions;
using Multimon.Core.Models;
using Multimon.Platform.Windows.Interop;

namespace Multimon.Platform.Windows.Display;

/// <summary>
/// Windows implementation of <see cref="IDisplayProfileService"/> over the CCD API.
/// Capture queries the active configuration; apply re-matches adapter ids (which drift
/// across reboots/driver reloads) using progressively more aggressive strategies until
/// <c>SetDisplayConfig</c> succeeds.
/// </summary>
public sealed class WindowsDisplayProfileService(Action<string>? trace = null) : IDisplayProfileService
{
    private const SdcFlags BaseApplyFlags =
        SdcFlags.Apply | SdcFlags.UseSuppliedDisplayConfig | SdcFlags.SaveToDatabase | SdcFlags.NoOptimization;

    private readonly Action<string> _trace = trace ?? (_ => { });

    public DisplaySetup CaptureCurrent()
    {
        if (!TryQuery(activeOnly: true, out var paths, out var modes, out var extras))
            throw new InvalidOperationException("Failed to query the current display configuration.");

        var setup = DisplaySetupMapper.ToDto(paths, modes, extras);
        AppendInactiveDisplays(setup, paths);
        return setup;
    }

    /// <summary>
    /// Adds displays that are physically connected but currently off (for example, turned off
    /// by another profile) to the captured setup as disabled entries, so a profile knows about
    /// every connected monitor rather than only the ones lit at capture time. Each is given its
    /// native (preferred) resolution and parked to the right of the active desktop; the user can
    /// then enable and place it in the editor. Off displays are dropped on apply (they stay off)
    /// unless the profile enables them.
    /// </summary>
    private static void AppendInactiveDisplays(DisplaySetup setup, DisplayConfigPathInfo[] activePaths)
    {
        if (!TryQueryInternal(activeOnly: false, out var allPaths, out _, out _))
            return;

        var activeTargets = new HashSet<(uint, uint)>();
        foreach (var p in activePaths)
            activeTargets.Add((p.targetInfo.adapterId.LowPart, p.targetInfo.id));

        // Park new off-displays to the right of everything currently on.
        var nextX = setup.Modes
            .Where(m => m.Source is not null)
            .Select(m => m.Source!.PositionX + (int)m.Source!.Width)
            .DefaultIfEmpty(0)
            .Max();

        var seen = new HashSet<(uint, uint)>();
        foreach (var p in allPaths)
        {
            if (!p.targetInfo.targetAvailable)
                continue;

            var key = (p.targetInfo.adapterId.LowPart, p.targetInfo.id);
            if (activeTargets.Contains(key) || !seen.Add(key))
                continue;

            // A target with no monitor attached has no preferred mode; skip empty ports.
            if (CcdInterop.GetTargetPreferredMode(p.targetInfo.adapterId, p.targetInfo.id) is not { } mode)
                continue;

            MonitorExtraInfo extra;
            try
            {
                extra = CcdInterop.GetMonitorAdditionalInfo(p.targetInfo.adapterId, p.targetInfo.id);
            }
            catch
            {
                extra = new MonitorExtraInfo { Valid = false };
            }

            var targetAdapter = new Luid { Low = p.targetInfo.adapterId.LowPart, High = p.targetInfo.adapterId.HighPart };
            var sourceAdapter = new Luid { Low = p.sourceInfo.adapterId.LowPart, High = p.sourceInfo.adapterId.HighPart };

            // Keep Modes and Monitors parallel: a target mode (carrying the EDID identity) then a
            // source mode (carrying geometry), with a matching Monitors entry for each index.
            var targetIdx = setup.Modes.Count;
            setup.Modes.Add(new DisplayMode
            {
                InfoType = DisplayModeInfoType.Target,
                Id = p.targetInfo.id,
                AdapterId = targetAdapter,
                Target = new TargetMode { VideoSignal = ToVideoSignal(mode.Signal) },
            });
            setup.Monitors.Add(new MonitorInfo
            {
                Valid = extra.Valid,
                ManufactureId = extra.ManufactureId,
                ProductCodeId = extra.ProductCodeId,
                DevicePath = extra.DevicePath,
                FriendlyName = extra.FriendlyName,
            });

            var sourceIdx = setup.Modes.Count;
            setup.Modes.Add(new DisplayMode
            {
                InfoType = DisplayModeInfoType.Source,
                Id = p.sourceInfo.id,
                AdapterId = sourceAdapter,
                Source = new SourceMode
                {
                    Width = mode.Width,
                    Height = mode.Height,
                    PixelFormat = DisplayPixelFormat.Bpp32,
                    PositionX = nextX,
                    PositionY = 0,
                },
            });
            setup.Monitors.Add(new MonitorInfo { Valid = false });

            setup.Paths.Add(new DisplayPath
            {
                Flags = p.flags,
                Enabled = false,
                Source = new PathSource
                {
                    AdapterId = sourceAdapter,
                    Id = p.sourceInfo.id,
                    ModeInfoIdx = (uint)sourceIdx,
                },
                Target = new PathTarget
                {
                    AdapterId = targetAdapter,
                    Id = p.targetInfo.id,
                    ModeInfoIdx = (uint)targetIdx,
                    OutputTechnology = (DisplayVideoOutputTechnology)(uint)p.targetInfo.outputTechnology,
                    Rotation = DisplayRotation.Identity,
                    Scaling = DisplayScaling.Identity,
                    RefreshRate = new Rational { Numerator = mode.Signal.vSyncFreq.numerator, Denominator = mode.Signal.vSyncFreq.denominator },
                    ScanLineOrdering = DisplayScanLineOrdering.Progressive,
                    TargetAvailable = true,
                },
            });

            nextX += (int)mode.Width;
        }
    }

    private static VideoSignalInfo ToVideoSignal(DisplayConfigVideoSignalInfo v) => new()
    {
        PixelRate = v.pixelRate,
        HSyncFreq = new Rational { Numerator = v.hSyncFreq.numerator, Denominator = v.hSyncFreq.denominator },
        VSyncFreq = new Rational { Numerator = v.vSyncFreq.numerator, Denominator = v.vSyncFreq.denominator },
        ActiveSize = new Region2D { Cx = v.activeSize.cx, Cy = v.activeSize.cy },
        TotalSize = new Region2D { Cx = v.totalSize.cx, Cy = v.totalSize.cy },
        VideoStandard = (DisplayVideoSignalStandard)(uint)v.videoStandard,
        ScanLineOrdering = (DisplayScanLineOrdering)(uint)v.ScanLineOrdering,
    };

    public ApplyResult Apply(DisplaySetup setup)
    {
        // Reduce to the enabled displays only. Anything omitted from the supplied config is
        // turned off by Windows, which is how a profile disables a display.
        var active = DisplayConfig.ActiveSubset(setup);
        if (active.Paths.Count == 0)
            return ApplyResult.Fail("Profile has no enabled displays.");

        // Snapshot of the live configuration, used to re-map drifted adapter ids.
        if (!TryQuery(activeOnly: false, out var currentPaths, out var currentModes, out var currentExtras))
        {
            return ApplyResult.Fail("Failed to query the current display configuration.");
        }

        // Strategy 1: match adapter ids by stable source/target ids.
        var (paths, modes, _) = DisplaySetupMapper.FromDto(active);
        MatchByStableIds(paths, modes, currentPaths);
        if (TrySet(paths, modes, out var status))
            return ApplyResult.Ok(ApplyStrategy.IdMatch);
        _trace($"Strategy IdMatch failed (status {status}).");

        // Strategy 2: match by EDID friendly name / device path.
        var (_, _, savedExtras) = DisplaySetupMapper.FromDto(active);
        var (paths2, modes2, _) = DisplaySetupMapper.FromDto(active);
        if (savedExtras.Length > 0 && currentExtras.Length > 0
            && MatchByFriendlyName(paths2, modes2, savedExtras, currentModes, currentExtras))
        {
            if (TrySet(paths2, modes2, out status))
                return ApplyResult.Ok(ApplyStrategy.FriendlyNameMatch);
            _trace($"Strategy FriendlyNameMatch failed (status {status}).");
        }

        // Strategy 3: aggressively replace every reference to each drifted adapter id.
        var (paths3, modes3, _) = DisplaySetupMapper.FromDto(active);
        MatchByAggressiveReplace(paths3, modes3, currentPaths);
        if (TrySet(paths3, modes3, addAllowChanges: true, out status))
            return ApplyResult.Ok(ApplyStrategy.AggressiveIdMatch);

        return ApplyResult.Fail($"All matching strategies failed (last status {status}).");
    }

    // ---- querying ----------------------------------------------------------

    private bool TryQuery(
        bool activeOnly,
        out DisplayConfigPathInfo[] paths,
        out DisplayConfigModeInfo[] modes,
        out MonitorExtraInfo[] extras)
        => TryQueryInternal(activeOnly, out paths, out modes, out extras);

    private static bool TryQueryInternal(
        bool activeOnly,
        out DisplayConfigPathInfo[] paths,
        out DisplayConfigModeInfo[] modes,
        out MonitorExtraInfo[] extras)
    {
        paths = [];
        modes = [];
        extras = [];

        var flags = activeOnly ? QueryDisplayFlags.OnlyActivePaths : QueryDisplayFlags.AllPaths;
        if (CcdInterop.GetDisplayConfigBufferSizes(flags, out var numPaths, out var numModes) != 0)
            return false;

        paths = new DisplayConfigPathInfo[numPaths];
        modes = new DisplayConfigModeInfo[numModes];
        if (CcdInterop.QueryDisplayConfig(flags, ref numPaths, paths, ref numModes, modes, IntPtr.Zero) != 0)
            return false;

        modes = CompactModes(modes);
        paths = CompactPaths(paths);
        extras = QueryExtras(modes);
        return true;
    }

    private static DisplayConfigModeInfo[] CompactModes(DisplayConfigModeInfo[] modes)
    {
        var valid = modes.Where(m => m.infoType != DisplayConfigModeInfoType.Zero).ToArray();
        return valid.Length > 0 ? valid : modes;
    }

    private static DisplayConfigPathInfo[] CompactPaths(DisplayConfigPathInfo[] paths)
    {
        var valid = paths.Where(p => p.targetInfo.targetAvailable).ToArray();
        return valid.Length > 0 ? valid : paths;
    }

    private static MonitorExtraInfo[] QueryExtras(DisplayConfigModeInfo[] modes)
    {
        var extras = new MonitorExtraInfo[modes.Length];
        for (var i = 0; i < modes.Length; i++)
        {
            if (modes[i].infoType != DisplayConfigModeInfoType.Target)
                continue;
            try
            {
                extras[i] = CcdInterop.GetMonitorAdditionalInfo(modes[i].adapterId, modes[i].id);
            }
            catch
            {
                extras[i] = new MonitorExtraInfo { Valid = false };
            }
        }
        return extras;
    }

    // ---- applying ----------------------------------------------------------

    private bool TrySet(DisplayConfigPathInfo[] paths, DisplayConfigModeInfo[] modes, out int status)
        => TrySet(paths, modes, addAllowChanges: false, out status);

    private bool TrySet(
        DisplayConfigPathInfo[] paths,
        DisplayConfigModeInfo[] modes,
        bool addAllowChanges,
        out int status)
    {
        var flags = addAllowChanges ? BaseApplyFlags | SdcFlags.AllowChanges : BaseApplyFlags;
        status = CcdInterop.SetDisplayConfig((uint)paths.Length, paths, (uint)modes.Length, modes, flags);
        if (status == 0)
            return true;

        if (!addAllowChanges)
        {
            // Retry once allowing Windows to adjust the supplied config.
            status = CcdInterop.SetDisplayConfig(
                (uint)paths.Length, paths, (uint)modes.Length, modes, BaseApplyFlags | SdcFlags.AllowChanges);
        }
        return status == 0;
    }

    // ---- matching strategies ----------------------------------------------

    private static void MatchByStableIds(
        DisplayConfigPathInfo[] paths,
        DisplayConfigModeInfo[] modes,
        DisplayConfigPathInfo[] current)
    {
        // The adapter id changes across restarts, but the source/target ids are stable.
        for (var i = 0; i < paths.Length; i++)
        {
            for (var j = 0; j < current.Length; j++)
            {
                if (paths[i].sourceInfo.id == current[j].sourceInfo.id
                    && paths[i].targetInfo.id == current[j].targetInfo.id)
                {
                    paths[i].sourceInfo.adapterId.LowPart = current[j].sourceInfo.adapterId.LowPart;
                    paths[i].targetInfo.adapterId.LowPart = current[j].targetInfo.adapterId.LowPart;
                    break;
                }
            }
        }

        for (var iMode = 0; iMode < modes.Length; iMode++)
        {
            for (var iPath = 0; iPath < paths.Length; iPath++)
            {
                if (modes[iMode].id != paths[iPath].targetInfo.id
                    || modes[iMode].infoType != DisplayConfigModeInfoType.Target)
                    continue;

                for (var iSource = 0; iSource < modes.Length; iSource++)
                {
                    if (modes[iSource].id == paths[iPath].sourceInfo.id
                        && modes[iSource].adapterId.LowPart == modes[iMode].adapterId.LowPart
                        && modes[iSource].infoType == DisplayConfigModeInfoType.Source)
                    {
                        modes[iSource].adapterId.LowPart = paths[iPath].sourceInfo.adapterId.LowPart;
                        break;
                    }
                }

                modes[iMode].adapterId.LowPart = paths[iPath].targetInfo.adapterId.LowPart;
                break;
            }
        }
    }

    private static bool MatchByFriendlyName(
        DisplayConfigPathInfo[] paths,
        DisplayConfigModeInfo[] modes,
        MonitorExtraInfo[] savedExtras,
        DisplayConfigModeInfo[] currentModes,
        MonitorExtraInfo[] currentExtras)
    {
        var matchedAny = false;

        for (var iMode = 0; iMode < modes.Length && iMode < savedExtras.Length; iMode++)
        {
            var savedName = savedExtras[iMode].FriendlyName;
            if (string.IsNullOrEmpty(savedName))
                continue;

            for (var iCur = 0; iCur < currentExtras.Length && iCur < currentModes.Length; iCur++)
            {
                if (!string.Equals(currentExtras[iCur].FriendlyName, savedName, StringComparison.Ordinal))
                    continue;

                var originalId = modes[iMode].adapterId;
                var newAdapter = currentModes[iCur].adapterId;

                for (var iPath = 0; iPath < paths.Length; iPath++)
                {
                    if (paths[iPath].targetInfo.adapterId.LowPart == originalId.LowPart
                        && paths[iPath].targetInfo.adapterId.HighPart == originalId.HighPart)
                    {
                        paths[iPath].targetInfo.adapterId = newAdapter;
                        paths[iPath].sourceInfo.adapterId = newAdapter;
                        paths[iPath].targetInfo.id = currentModes[iCur].id;
                    }
                }

                for (var iFix = 0; iFix < modes.Length; iFix++)
                {
                    if (modes[iFix].adapterId.LowPart == originalId.LowPart
                        && modes[iFix].adapterId.HighPart == originalId.HighPart)
                    {
                        modes[iFix].adapterId = newAdapter;
                    }
                }

                modes[iMode].adapterId = newAdapter;
                modes[iMode].id = currentModes[iCur].id;
                matchedAny = true;
                break;
            }
        }

        return matchedAny;
    }

    private static void MatchByAggressiveReplace(
        DisplayConfigPathInfo[] paths,
        DisplayConfigModeInfo[] modes,
        DisplayConfigPathInfo[] current)
    {
        for (var i = 0; i < paths.Length; i++)
        {
            for (var j = 0; j < current.Length; j++)
            {
                if (paths[i].sourceInfo.id != current[j].sourceInfo.id
                    || paths[i].targetInfo.id != current[j].targetInfo.id)
                    continue;

                var oldId = paths[i].sourceInfo.adapterId.LowPart;
                var newId = current[j].sourceInfo.adapterId.LowPart;

                for (var k = 0; k < paths.Length; k++)
                {
                    if (paths[k].sourceInfo.adapterId.LowPart == oldId)
                        paths[k].sourceInfo.adapterId.LowPart = newId;
                    if (paths[k].targetInfo.adapterId.LowPart == oldId)
                        paths[k].targetInfo.adapterId.LowPart = newId;
                }

                for (var k = 0; k < modes.Length; k++)
                {
                    if (modes[k].adapterId.LowPart == oldId)
                        modes[k].adapterId.LowPart = newId;
                }

                break;
            }
        }
    }
}
