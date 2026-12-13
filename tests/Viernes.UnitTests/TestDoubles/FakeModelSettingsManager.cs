using Viernes.Core.Abstractions;
using Viernes.Core.LanguageModel;

namespace Viernes.UnitTests.TestDoubles;

/// <summary>
/// In-memory settings manager: rejects blank model names and can simulate a write failure.
/// </summary>
internal sealed class FakeModelSettingsManager : IModelSettingsManager
{
    public ModelPreferences Current { get; private set; } = new("qwen3:4b-instruct", 0.3);

    public Exception? ApplyFailure { get; set; }

    public int ApplyCount { get; private set; }

    public IReadOnlyList<string> Validate(ModelPreferences preferences) =>
        string.IsNullOrWhiteSpace(preferences.Model) ? ["Model is required."] : [];

    public Task ApplyAsync(ModelPreferences preferences, CancellationToken cancellationToken)
    {
        if (ApplyFailure is not null)
        {
            throw ApplyFailure;
        }

        ApplyCount++;
        Current = preferences;
        return Task.CompletedTask;
    }
}
