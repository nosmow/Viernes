using Viernes.Core.Abstractions;
using Viernes.Core.Voice;

namespace Viernes.UnitTests.TestDoubles;

/// <summary>
/// Recognizer stub that returns queued texts, one per utterance, and records the audio it received.
/// </summary>
internal sealed class ScriptedSpeechRecognizer : ISpeechRecognizer
{
    private readonly Queue<string> texts = new();

    public ScriptedSpeechRecognizer(params string[] texts)
    {
        foreach (var text in texts)
        {
            this.texts.Enqueue(text);
        }
    }

    public List<float[]> Utterances { get; } = [];

    public VoiceFailure? Failure { get; set; }

    public VoiceFailure? CheckAvailability() => Failure;

    public int ReleaseCount { get; private set; }

    public Task PrepareAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task ReleaseAsync()
    {
        ReleaseCount++;
        return Task.CompletedTask;
    }

    public Task<Transcription> TranscribeAsync(float[] samples, CancellationToken cancellationToken)
    {
        Utterances.Add(samples);
        var text = texts.Count > 0 ? texts.Dequeue() : string.Empty;
        return Task.FromResult(new Transcription(text, TimeSpan.FromMilliseconds(10)));
    }
}
