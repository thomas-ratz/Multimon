using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using Multimon.Core.Abstractions;
using Multimon.Core.Models;

namespace Multimon.Platform.Windows.Storage;

/// <summary>
/// Stores one indented JSON file per profile under a profiles directory (by default
/// %AppData%\Multimon\profiles). Reads tolerate individually corrupt files by skipping them.
/// </summary>
public sealed class JsonProfileStore : IProfileStore
{
    private static readonly JsonSerializerOptions Options = CreateOptions();

    private readonly string _directory;

    public JsonProfileStore(string? directory = null)
    {
        _directory = directory ?? MultimonPaths.ProfilesDir;
        Directory.CreateDirectory(_directory);
    }

    public IReadOnlyList<Profile> LoadAll()
    {
        var profiles = new List<Profile>();
        foreach (var file in Directory.EnumerateFiles(_directory, "*.json"))
        {
            var profile = TryRead(file);
            if (profile is not null)
                profiles.Add(profile);
        }
        return profiles.OrderBy(p => p.Name, StringComparer.OrdinalIgnoreCase).ToList();
    }

    public Profile? Load(string name)
    {
        var path = PathFor(name);
        return File.Exists(path) ? TryRead(path) : null;
    }

    public bool Exists(string name) => File.Exists(PathFor(name));

    public void Save(Profile profile)
    {
        Directory.CreateDirectory(_directory);
        var json = JsonSerializer.Serialize(profile, Options);
        File.WriteAllText(PathFor(profile.Name), json);
    }

    public void Delete(string name)
    {
        var path = PathFor(name);
        if (File.Exists(path))
            File.Delete(path);
    }

    private static Profile? TryRead(string path)
    {
        try
        {
            return JsonSerializer.Deserialize<Profile>(File.ReadAllText(path), Options);
        }
        catch
        {
            return null;
        }
    }

    private string PathFor(string name) => Path.Combine(_directory, Sanitize(name) + ".json");

    private static string Sanitize(string name)
    {
        var cleaned = name.Trim();
        foreach (var invalid in Path.GetInvalidFileNameChars())
            cleaned = cleaned.Replace(invalid.ToString(), string.Empty);
        return cleaned;
    }

    private static JsonSerializerOptions CreateOptions()
    {
        var options = new JsonSerializerOptions
        {
            WriteIndented = true,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            // Keep profile files human-readable: do not escape '+', unicode, etc. Safe here
            // because these files are never embedded in HTML/JS.
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        };
        options.Converters.Add(new JsonStringEnumConverter());
        options.Converters.Add(new HotkeyJsonConverter());
        return options;
    }
}
