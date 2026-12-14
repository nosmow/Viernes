using Viernes.Application.Assistant;
using Viernes.Application.Automation;
using Viernes.Application.Conversation;
using Viernes.Application.Voice;
using Viernes.Infrastructure.AI.Ollama;
using Viernes.Infrastructure.Updates;
using Viernes.Infrastructure.Voice.Piper;
using Viernes.Infrastructure.Voice.Whisper;

namespace Viernes.App.Configuration;

/// <summary>
/// Settings ready to use. When a section was invalid it holds the defaults and <see cref="Problems"/> explains why.
/// </summary>
public sealed record LoadedSettings(
    OllamaOptions Ollama,
    ConversationSettings Conversation,
    AssistantOptions Assistant,
    VoiceOptions Voice,
    WhisperOptions Whisper,
    PiperOptions Piper,
    AutomationOptions Automation,
    IReadOnlyList<string> Problems)
{
    public LoggingOptions Logging { get; init; } = new();

    public UpdateOptions Updates { get; init; } = new();

    public SetupOptions Setup { get; init; } = new();

    public AppearanceOptions Appearance { get; init; } = new();

    public bool HasProblems => Problems.Count > 0;
}
