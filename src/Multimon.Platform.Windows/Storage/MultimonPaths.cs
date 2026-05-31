namespace Multimon.Platform.Windows.Storage;

/// <summary>Well-known on-disk locations for Multimon data under %AppData%\Multimon.</summary>
public static class MultimonPaths
{
    public static string Root { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Multimon");

    public static string ProfilesDir { get; } = Path.Combine(Root, "profiles");

    public static string LogsDir { get; } = Path.Combine(Root, "logs");

    public static string SettingsFile { get; } = Path.Combine(Root, "settings.json");
}
