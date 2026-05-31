using Multimon.Core.Models;
using Multimon.Platform.Windows.Storage;

namespace Multimon.Core.Tests;

public sealed class JsonProfileStoreTests : IDisposable
{
    private readonly string _dir;
    private readonly JsonProfileStore _store;

    public JsonProfileStoreTests()
    {
        _dir = Path.Combine(Path.GetTempPath(), "MultimonTests_" + Guid.NewGuid().ToString("N"));
        _store = new JsonProfileStore(_dir);
    }

    [Fact]
    public void SaveThenLoad_RoundTripsIncludingHotkey()
    {
        var profile = new Profile
        {
            Name = "Gaming",
            Hotkey = new Hotkey(true, true, false, false, "1"),
            Display = SampleSetup(),
        };

        _store.Save(profile);
        var loaded = _store.Load("Gaming");

        Assert.NotNull(loaded);
        Assert.Equal("Gaming", loaded!.Name);
        Assert.Equal(new Hotkey(true, true, false, false, "1"), loaded.Hotkey);
        Assert.Single(loaded.Display.Paths);
        Assert.Equal(DisplayVideoOutputTechnology.Hdmi, loaded.Display.Paths[0].Target.OutputTechnology);
    }

    [Fact]
    public void Hotkey_IsPersistedAsCompactString()
    {
        _store.Save(new Profile { Name = "P", Hotkey = new Hotkey(true, false, true, false, "F5"), Display = new DisplaySetup() });

        var json = File.ReadAllText(Path.Combine(_dir, "P.json"));

        Assert.Contains("\"Ctrl+Shift+F5\"", json);
    }

    [Fact]
    public void LoadAll_SkipsCorruptFiles()
    {
        _store.Save(new Profile { Name = "Good", Display = new DisplaySetup() });
        File.WriteAllText(Path.Combine(_dir, "Bad.json"), "{ this is not valid json");

        var all = _store.LoadAll();

        Assert.Single(all);
        Assert.Equal("Good", all[0].Name);
    }

    [Fact]
    public void Delete_RemovesProfile()
    {
        _store.Save(new Profile { Name = "Temp", Display = new DisplaySetup() });
        Assert.True(_store.Exists("Temp"));

        _store.Delete("Temp");

        Assert.False(_store.Exists("Temp"));
    }

    private static DisplaySetup SampleSetup() => new()
    {
        Paths =
        [
            new DisplayPath
            {
                Source = new PathSource { Id = 0, ModeInfoIdx = 1 },
                Target = new PathTarget
                {
                    Id = 256,
                    OutputTechnology = DisplayVideoOutputTechnology.Hdmi,
                    Rotation = DisplayRotation.Identity,
                    RefreshRate = new Rational { Numerator = 144, Denominator = 1 },
                    TargetAvailable = true,
                },
            },
        ],
    };

    public void Dispose()
    {
        if (Directory.Exists(_dir))
            Directory.Delete(_dir, recursive: true);
    }
}
