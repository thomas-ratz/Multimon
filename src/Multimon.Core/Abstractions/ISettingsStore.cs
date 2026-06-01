using Multimon.Core.Models;

namespace Multimon.Core.Abstractions;

/// <summary>Loads and persists the application settings.</summary>
public interface ISettingsStore
{
    AppSettings Load();

    void Save(AppSettings settings);
}
