using System.Text.Json;
using Multimon.Core.Abstractions;
using Multimon.Core.Models;

namespace Multimon.Platform.Windows.Storage;

/// <summary>
/// Persists <see cref="AppSettings"/> as a single JSON file (by default
/// %AppData%\Multimon\settings.json). A missing or corrupt file yields defaults.
/// </summary>
public sealed class JsonSettingsStore : ISettingsStore
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    private readonly string _path;

    public JsonSettingsStore(string? path = null)
    {
        _path = path ?? MultimonPaths.SettingsFile;
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
    }

    public AppSettings Load()
    {
        try
        {
            return File.Exists(_path)
                ? JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(_path), Options) ?? new AppSettings()
                : new AppSettings();
        }
        catch
        {
            return new AppSettings();
        }
    }

    public void Save(AppSettings settings)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        File.WriteAllText(_path, JsonSerializer.Serialize(settings, Options));
    }
}
