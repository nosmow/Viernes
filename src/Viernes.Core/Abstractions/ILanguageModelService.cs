using Viernes.Core.LanguageModel;

namespace Viernes.Core.Abstractions;

/// <summary>
/// Provider-agnostic access to a chat language model, so the model or runtime can change without touching use cases.
/// </summary>
public interface ILanguageModelService
{
    string ModelName { get; }

    Task<ModelAvailability> CheckAvailabilityAsync(CancellationToken cancellationToken);

    /// <summary>Names of the models installed in the local runtime.</summary>
    /// <exception cref="LanguageModelException">The runtime could not be reached.</exception>
    Task<IReadOnlyList<string>> ListInstalledModelsAsync(CancellationToken cancellationToken);

    /// <exception cref="LanguageModelException">The model could not produce an answer.</exception>
    Task<ChatCompletion> CompleteAsync(ChatRequest request, CancellationToken cancellationToken);

    /// <exception cref="LanguageModelException">The model could not produce an answer.</exception>
    IAsyncEnumerable<ChatStreamUpdate> StreamAsync(ChatRequest request, CancellationToken cancellationToken);
}
