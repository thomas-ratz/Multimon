using Multimon.Core;
using Multimon.Core.Models;

namespace Multimon.Core.Tests;

public class ProfileManagerTests
{
    [Fact]
    public void Apply_UnknownProfile_Fails()
    {
        var manager = new ProfileManager(new FakeProfileStore(), new FakeDisplayService());

        var result = manager.Apply("missing");

        Assert.False(result.Success);
        Assert.Contains("missing", result.Message);
    }

    [Fact]
    public void Apply_ExistingProfile_AppliesItsDisplaySetup()
    {
        var store = new FakeProfileStore();
        var display = new FakeDisplayService();
        var setup = new DisplaySetup();
        store.Save(new Profile { Name = "Gaming", Display = setup });
        var manager = new ProfileManager(store, display);

        var result = manager.Apply("Gaming");

        Assert.True(result.Success);
        Assert.Same(setup, display.LastApplied);
    }

    [Fact]
    public void Apply_PropagatesFailureFromDisplayService()
    {
        var store = new FakeProfileStore();
        var display = new FakeDisplayService { NextResult = ApplyResult.Fail("boom") };
        store.Save(new Profile { Name = "X", Display = new DisplaySetup() });
        var manager = new ProfileManager(store, display);

        var result = manager.Apply("X");

        Assert.False(result.Success);
        Assert.Equal("boom", result.Message);
    }

    [Fact]
    public void SaveCurrentAs_CapturesCurrentAndStores()
    {
        var store = new FakeProfileStore();
        var display = new FakeDisplayService();
        var manager = new ProfileManager(store, display);

        var profile = manager.SaveCurrentAs("Work", new Hotkey(true, true, false, false, "1"));

        Assert.Equal(1, display.CaptureCount);
        Assert.True(store.Exists("Work"));
        Assert.Equal("Work", profile.Name);
        Assert.Equal("1", profile.Hotkey!.Key);
    }

    [Fact]
    public void SaveCurrentAs_TrimsName_AndRejectsEmpty()
    {
        var manager = new ProfileManager(new FakeProfileStore(), new FakeDisplayService());

        Assert.Equal("Work", manager.SaveCurrentAs("  Work  ").Name);
        Assert.Throws<ArgumentException>(() => manager.SaveCurrentAs("   "));
    }

    [Fact]
    public void SetHotkey_UpdatesExistingProfile()
    {
        var store = new FakeProfileStore();
        store.Save(new Profile { Name = "P", Display = new DisplaySetup() });
        var manager = new ProfileManager(store, new FakeDisplayService());

        manager.SetHotkey("P", new Hotkey(false, true, false, false, "F5"));
        Assert.Equal("F5", store.Load("P")!.Hotkey!.Key);

        manager.SetHotkey("P", null);
        Assert.Null(store.Load("P")!.Hotkey);
    }

    [Fact]
    public void SetHotkey_ReassigningCombo_ClearsItFromOtherProfile()
    {
        var store = new FakeProfileStore();
        var combo = new Hotkey(true, true, false, false, "1");
        store.Save(new Profile { Name = "A", Display = new DisplaySetup(), Hotkey = combo });
        store.Save(new Profile { Name = "B", Display = new DisplaySetup() });
        var manager = new ProfileManager(store, new FakeDisplayService());

        manager.SetHotkey("B", combo);

        Assert.Null(store.Load("A")!.Hotkey);                 // taken away from A
        Assert.Equal(combo, store.Load("B")!.Hotkey);         // now owned by B
    }

    [Fact]
    public void SetHotkey_SameProfileSameCombo_Keeps()
    {
        var store = new FakeProfileStore();
        var combo = new Hotkey(false, true, false, false, "F5");
        store.Save(new Profile { Name = "A", Display = new DisplaySetup(), Hotkey = combo });
        var manager = new ProfileManager(store, new FakeDisplayService());

        manager.SetHotkey("A", combo);

        Assert.Equal(combo, store.Load("A")!.Hotkey);
    }

    [Fact]
    public void Delete_RemovesProfile()
    {
        var store = new FakeProfileStore();
        store.Save(new Profile { Name = "Gone", Display = new DisplaySetup() });
        var manager = new ProfileManager(store, new FakeDisplayService());

        manager.Delete("Gone");

        Assert.False(store.Exists("Gone"));
    }
}
