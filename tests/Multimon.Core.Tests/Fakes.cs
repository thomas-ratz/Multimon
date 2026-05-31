using Multimon.Core.Abstractions;
using Multimon.Core.Models;

namespace Multimon.Core.Tests;

/// <summary>In-memory profile store for testing the manager without touching disk.</summary>
internal sealed class FakeProfileStore : IProfileStore
{
    private readonly Dictionary<string, Profile> _profiles = new(StringComparer.OrdinalIgnoreCase);

    public IReadOnlyList<Profile> LoadAll() => _profiles.Values.ToList();

    public Profile? Load(string name) => _profiles.GetValueOrDefault(name);

    public bool Exists(string name) => _profiles.ContainsKey(name);

    public void Save(Profile profile) => _profiles[profile.Name] = profile;

    public void Delete(string name) => _profiles.Remove(name);
}

/// <summary>Records apply calls and returns a configurable result; captures a fixed setup.</summary>
internal sealed class FakeDisplayService : IDisplayProfileService
{
    private readonly DisplaySetup _captured;

    public FakeDisplayService(DisplaySetup? captured = null) =>
        _captured = captured ?? new DisplaySetup();

    public ApplyResult NextResult { get; set; } = ApplyResult.Ok(ApplyStrategy.Direct);

    public DisplaySetup? LastApplied { get; private set; }

    public int CaptureCount { get; private set; }

    public DisplaySetup CaptureCurrent()
    {
        CaptureCount++;
        return _captured;
    }

    public ApplyResult Apply(DisplaySetup setup)
    {
        LastApplied = setup;
        return NextResult;
    }
}
