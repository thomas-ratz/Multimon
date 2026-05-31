using System.Text.Json;
using System.Text.Json.Serialization;
using Multimon.Core;
using Multimon.Core.Abstractions;
using Multimon.Platform.Windows.Display;
using Multimon.Platform.Windows.Storage;

// Headless entry point. No WPF is loaded on this path: it composes the engine and runs a
// single command. Intended for scripts, Task Scheduler, Stream Deck, and other automation.

var arguments = new ArgumentList(args);
var debug = arguments.HasFlag("--debug");

IProfileStore store = new JsonProfileStore();
IDisplayProfileService display = new WindowsDisplayProfileService(debug ? Console.Error.WriteLine : null);
var manager = new ProfileManager(store, display);

try
{
    if (arguments.TryGetValue("--apply", out var applyName))
        return Apply(manager, applyName);

    if (arguments.TryGetValue("--save", out var saveName))
        return Save(manager, saveName);

    if (arguments.TryGetValue("--delete", out var deleteName))
        return Delete(manager, deleteName);

    if (arguments.HasFlag("--list"))
        return List(manager);

    if (arguments.HasFlag("--print"))
        return Print(display);

    PrintUsage();
    return 0;
}
catch (Exception ex)
{
    Console.Error.WriteLine($"Error: {ex.Message}");
    return 1;
}

static int Apply(ProfileManager manager, string name)
{
    var result = manager.Apply(name);
    if (result.Success)
    {
        Console.WriteLine($"Applied '{name}' (matched via {result.Strategy}).");
        return 0;
    }

    Console.Error.WriteLine($"Failed to apply '{name}': {result.Message}");
    return 1;
}

static int Save(ProfileManager manager, string name)
{
    var profile = manager.SaveCurrentAs(name);
    Console.WriteLine($"Saved current display configuration as '{profile.Name}'.");
    return 0;
}

static int Delete(ProfileManager manager, string name)
{
    if (!manager.Exists(name))
    {
        Console.Error.WriteLine($"Profile '{name}' does not exist.");
        return 1;
    }

    manager.Delete(name);
    Console.WriteLine($"Deleted profile '{name}'.");
    return 0;
}

static int List(ProfileManager manager)
{
    var profiles = manager.GetProfiles();
    if (profiles.Count == 0)
    {
        Console.WriteLine("No profiles saved yet.");
        return 0;
    }

    foreach (var profile in profiles)
    {
        var hotkey = profile.Hotkey is null ? string.Empty : $"  [{profile.Hotkey}]";
        Console.WriteLine($"{profile.Name}{hotkey}");
    }
    return 0;
}

static int Print(IDisplayProfileService display)
{
    var setup = display.CaptureCurrent();
    var options = new JsonSerializerOptions
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter() },
    };
    Console.WriteLine(JsonSerializer.Serialize(setup, options));
    return 0;
}

static void PrintUsage()
{
    Console.WriteLine(
        """
        Multimon command-line utility

        Usage:
          multimon --apply  <name>   Apply a saved profile
          multimon --save   <name>   Save the current display configuration as a profile
          multimon --delete <name>   Delete a saved profile
          multimon --list            List saved profiles
          multimon --print           Print the current display configuration as JSON
          multimon --debug ...       Add verbose diagnostics to the chosen command

        Examples:
          multimon --apply "Gaming"
          multimon --save "Work"
        """);
}

/// <summary>Minimal argument reader supporting "--flag" and "--key value".</summary>
file sealed class ArgumentList(string[] args)
{
    private readonly string[] _args = args;

    public bool HasFlag(string name) =>
        _args.Any(a => string.Equals(a, name, StringComparison.OrdinalIgnoreCase));

    public bool TryGetValue(string name, out string value)
    {
        for (var i = 0; i < _args.Length - 1; i++)
        {
            if (string.Equals(_args[i], name, StringComparison.OrdinalIgnoreCase))
            {
                value = _args[i + 1];
                return true;
            }
        }
        value = string.Empty;
        return false;
    }
}
