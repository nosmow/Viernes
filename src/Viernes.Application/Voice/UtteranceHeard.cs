using Viernes.Core.Voice;

namespace Viernes.Application.Voice;

/// <summary>
/// Diagnostics for one utterance: how long it lasted and whether it activated the assistant.
/// </summary>
public sealed record UtteranceHeard(TimeSpan AudioDuration, Transcription Transcription, WakeWordMatch Match);
