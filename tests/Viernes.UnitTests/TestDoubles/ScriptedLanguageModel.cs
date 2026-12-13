using System.Runtime.CompilerServices;
using Viernes.Core.Abstractions;
using Viernes.Core.LanguageModel;
using Viernes.Core.Tools;

namespace Viernes.UnitTests.TestDoubles;

/// <summary>
/// Language model stub that plays queued answers (text, failures or a wait until cancelled) and records requests.
/// </summary>
internal sealed class ScriptedLanguageModel : ILanguageModelService
{
    private readonly Queue<Func<CancellationToken, Task<ChatCompletion>>> answers = new();

    public ScriptedLanguageModel(string modelName = "scripted")
    {
        ModelName = modelName;
    }

    public List<ChatRequest> Requests { get; } = [];

    public string ModelName { get; }

    public ModelAvailability Availability { get; set; } = ModelAvailability.Ready;

    public IReadOnlyList<string> InstalledModels { get; set; } = ["scripted"];

    public ScriptedLanguageModel Answer(string content)
    {
        answers.Enqueue(_ => Task.FromResult(new ChatCompletion(content, [], GenerationMetrics.Empty)));
        return this;
    }

    public ScriptedLanguageModel AnswerWithTools(params ToolCall[] calls)
    {
        answers.Enqueue(_ => Task.FromResult(new ChatCompletion(string.Empty, calls, GenerationMetrics.Empty)));
        return this;
    }

    public ScriptedLanguageModel Fail(LanguageModelFailure failure)
    {
        answers.Enqueue(_ => throw new LanguageModelException(failure, "Scripted failure."));
        return this;
    }

    /// <summary>Queues an answer that never arrives until the caller cancels.</summary>
    public ScriptedLanguageModel Hang()
    {
        answers.Enqueue(async token =>
        {
            await Task.Delay(Timeout.Infinite, token);
            throw new InvalidOperationException("Unreachable.");
        });
        return this;
    }

    public Task<ModelAvailability> CheckAvailabilityAsync(CancellationToken cancellationToken) =>
        Task.FromResult(Availability);

    public Task<IReadOnlyList<string>> ListInstalledModelsAsync(CancellationToken cancellationToken) =>
        Availability == ModelAvailability.ServiceUnavailable
            ? throw new LanguageModelException(LanguageModelFailure.ServiceUnavailable, "Scripted failure.")
            : Task.FromResult(InstalledModels);

    public Task<ChatCompletion> CompleteAsync(ChatRequest request, CancellationToken cancellationToken)
    {
        Requests.Add(request);
        return answers.Dequeue()(cancellationToken);
    }

    /// <summary>Streams the queued answer word by word, so callers see several deltas.</summary>
    public async IAsyncEnumerable<ChatStreamUpdate> StreamAsync(
        ChatRequest request,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var completion = await CompleteAsync(request, cancellationToken);
        var words = completion.Content.Split(' ');

        for (var index = 0; index < words.Length; index++)
        {
            var delta = index == 0 ? words[index] : " " + words[index];
            yield return new ChatStreamUpdate(delta, []);
        }

        yield return new ChatStreamUpdate(string.Empty, completion.ToolCalls) { FinalMetrics = completion.Metrics };
    }
}
