using Viernes.Application.Assistant;
using Viernes.Application.Conversation;
using Viernes.Infrastructure.AI.Ollama;

namespace Viernes.App.Configuration;

/// <summary>
/// Settings ready to use. When a section was invalid it holds the defaults and <see cref="Problems"/> explains why.
/// </summary>
public sealed record LoadedSettings(
    OllamaOptions Ollama,
    ConversationSettings Conversation,
    AssistantOptions Assistant,
    IReadOnlyList<string> Problems)
{
    public bool HasProblems => Problems.Count > 0;
}
