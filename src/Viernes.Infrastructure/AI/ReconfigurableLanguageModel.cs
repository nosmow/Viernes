using Viernes.Core.Abstractions;
using Viernes.Core.LanguageModel;

namespace Viernes.Infrastructure.AI;

/// <summary>
/// Forwards every call to the current language model and lets the settings swap it at runtime.
/// Requests already running keep using the instance they started with.
/// </summary>
public sealed class ReconfigurableLanguageModel : ILanguageModelService
{
    private ILanguageModelService current;

    public ReconfigurableLanguageModel(ILanguageModelService initial)
    {
        ArgumentNullException.ThrowIfNull(initial);
        current = initial;
    }

    public string ModelName => Current.ModelName;

    private ILanguageModelService Current => Volatile.Read(ref current);

    public void Replace(ILanguageModelService replacement)
    {
        ArgumentNullException.ThrowIfNull(replacement);
        Volatile.Write(ref current, replacement);
    }

    public Task<ModelAvailability> CheckAvailabilityAsync(CancellationToken cancellationToken) =>
        Current.CheckAvailabilityAsync(cancellationToken);

    public Task<IReadOnlyList<string>> ListInstalledModelsAsync(CancellationToken cancellationToken) =>
        Current.ListInstalledModelsAsync(cancellationToken);

    public Task<ChatCompletion> CompleteAsync(ChatRequest request, CancellationToken cancellationToken) =>
        Current.CompleteAsync(request, cancellationToken);

    public IAsyncEnumerable<ChatStreamUpdate> StreamAsync(ChatRequest request, CancellationToken cancellationToken) =>
        Current.StreamAsync(request, cancellationToken);
}
