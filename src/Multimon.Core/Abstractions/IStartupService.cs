namespace Multimon.Core.Abstractions;

/// <summary>Controls whether the app launches automatically when the user signs in.</summary>
public interface IStartupService
{
    bool IsEnabled { get; }

    void SetEnabled(bool enabled);
}
