namespace Viernes.Core.Voice;

/// <summary>
/// Text recognised in one utterance. <see cref="Text"/> is empty when no speech was found.
/// </summary>
public sealed record Transcription(string Text, TimeSpan ProcessingTime)
{
    public bool HasText => !string.IsNullOrWhiteSpace(Text);
}
