using Multimon.Core.Models;

namespace Multimon.Core.Abstractions;

/// <summary>Persists profiles. The default implementation stores one JSON file per profile.</summary>
public interface IProfileStore
{
    IReadOnlyList<Profile> LoadAll();

    Profile? Load(string name);

    bool Exists(string name);

    void Save(Profile profile);

    void Delete(string name);
}
