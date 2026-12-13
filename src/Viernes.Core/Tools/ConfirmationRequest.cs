namespace Viernes.Core.Tools;

/// <summary>
/// A sensitive action waiting for the user's yes or no.
/// </summary>
public sealed record ConfirmationRequest(string ToolName, string Question);
