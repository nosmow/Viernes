namespace Viernes.Application.Tools;

/// <summary>
/// Why requested arguments were rejected: <see cref="Detail"/> is English for the log, <see cref="UserMessage"/> Spanish for the user.
/// </summary>
public sealed record ToolArgumentProblem(string Detail, string UserMessage);
