using Viernes.Application.Voice;

namespace Viernes.App.ViewModels;

/// <summary>
/// Speech of one voice turn. It can pause to say a confirmation question and wait until it was heard,
/// so the microphone never hears the assistant, and then go on speaking the rest of the reply.
/// </summary>
internal sealed class VoiceTurnSpeech : IAsyncDisposable
{
    private readonly ReplySpeaker speaker;
    private readonly CancellationToken cancellationToken;
    private SpokenReply? current;
    private string? failureNote;

    private VoiceTurnSpeech(ReplySpeaker speaker, SpokenReply first, CancellationToken cancellationToken)
    {
        this.speaker = speaker;
        this.cancellationToken = cancellationToken;
        current = first;
    }

    /// <summary>Returns null when speech cannot start; the reason is already shown in the banner.</summary>
    public static VoiceTurnSpeech? TryStart(ReplySpeaker speaker, CancellationToken cancellationToken) =>
        speaker.TryStart(cancellationToken) is { } first ? new VoiceTurnSpeech(speaker, first, cancellationToken) : null;

    public void Append(string delta) => current?.Append(delta);

    /// <summary>Speaks what is pending plus <paramref name="text"/>, waits until heard, then starts a new reply.</summary>
    /// <exception cref="OperationCanceledException">The user interrupted the turn.</exception>
    public async Task SpeakAndWaitAsync(string text)
    {
        if (current is null)
        {
            return;
        }

        current.Append(" " + text);
        await FinishCurrentAsync();
        current = speaker.TryStart(cancellationToken);
    }

    /// <summary>Waits until the reply was heard; returns a note when speaking failed at some point.</summary>
    /// <exception cref="OperationCanceledException">The user interrupted the reply.</exception>
    public async Task<string?> FinishAsync()
    {
        await FinishCurrentAsync();
        return failureNote;
    }

    public async ValueTask DisposeAsync()
    {
        if (current is not null)
        {
            await current.DisposeAsync();
            current = null;
        }
    }

    private async Task FinishCurrentAsync()
    {
        if (current is null)
        {
            return;
        }

        failureNote = await speaker.FinishAsync(current) ?? failureNote;
        await DisposeAsync();
    }
}
