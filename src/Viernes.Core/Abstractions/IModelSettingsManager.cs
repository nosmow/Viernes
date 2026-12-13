using Viernes.Core.LanguageModel;

namespace Viernes.Core.Abstractions;

/// <summary>
/// Validates, persists and applies model preferences at runtime, without restarting the application.
/// </summary>
public interface IModelSettingsManager
{
    ModelPreferences Current { get; }

    /// <summary>Returns the problems found; an empty list means the preferences can be applied.</summary>
    IReadOnlyList<string> Validate(ModelPreferences preferences);

    /// <exception cref="ArgumentException">The preferences are invalid.</exception>
    /// <exception cref="IOException">The preferences could not be saved.</exception>
    Task ApplyAsync(ModelPreferences preferences, CancellationToken cancellationToken);
}
