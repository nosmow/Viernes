namespace Viernes.Application.Conversation;

/// <summary>
/// Persona and context-size limits for a conversation session.
/// </summary>
public sealed record ConversationSettings
{
    public const string SectionName = "Conversation";

    public const string DefaultSystemPrompt =
        "You are VIERNES, a local voice assistant running on the user's Windows computer. " +
        "Always answer in Spanish, briefly and clearly, because your answers are spoken aloud. " +
        "Use at most three sentences unless the user asks for detail. Do not use Markdown, lists or emojis. " +
        "Only use the tools you are given; never invent tools and never claim you did something you did not do. " +
        "If a request is ambiguous, ask one short clarifying question.";

    public string SystemPrompt { get; init; } = DefaultSystemPrompt;

    public int MaxHistoryMessages { get; init; } = 20;

    public int MaxContextCharacters { get; init; } = 12_000;
}
