using System.Runtime.CompilerServices;
using Viernes.Core.Abstractions;
using Viernes.Core.LanguageModel;

namespace Viernes.UnitTests.TestDoubles;

/// <summary>
/// Language model stub that returns queued answers (or throws queued exceptions) and records requests.
/// </summary>
internal sealed class ScriptedLanguageModel : ILanguageModelService
{
    private readonly Queue<Func<ChatCompletion>> answers = new();

    public List<ChatRequest> Requests { get; } = [];

    public string ModelName => "scripted";

    public ScriptedLanguageModel Answer(string content)
    {
        answers.Enqueue(() => new ChatCompletion(content, [], GenerationMetrics.Empty));
        return this;
    }

    public ScriptedLanguageModel Fail(LanguageModelFailure failure)
    {
        answers.Enqueue(() => throw new LanguageModelException(failure, "Scripted failure."));
        return this;
    }

    public Task<ModelAvailability> CheckAvailabilityAsync(CancellationToken cancellationToken) =>
        Task.FromResult(ModelAvailability.Ready);

    public Task<ChatCompletion> CompleteAsync(ChatRequest request, CancellationToken cancellationToken)
    {
        Requests.Add(request);
        return Task.FromResult(answers.Dequeue()());
    }

    public async IAsyncEnumerable<ChatStreamUpdate> StreamAsync(
        ChatRequest request,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var completion = await CompleteAsync(request, cancellationToken);
        yield return new ChatStreamUpdate(completion.Content, completion.ToolCalls) { FinalMetrics = completion.Metrics };
    }
}
