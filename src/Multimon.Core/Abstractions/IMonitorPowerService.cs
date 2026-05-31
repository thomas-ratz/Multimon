namespace Multimon.Core.Abstractions;

/// <summary>Controls monitor power state (the "turn off all monitors" convenience action).</summary>
public interface IMonitorPowerService
{
    /// <summary>Puts all monitors into standby. They wake on mouse/keyboard input.</summary>
    void TurnOffAllMonitors();
}
