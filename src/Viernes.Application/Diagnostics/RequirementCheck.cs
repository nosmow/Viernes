namespace Viernes.Application.Diagnostics;

/// <summary>
/// Result of checking one requirement. <paramref name="Value"/> is the measured value, already formatted.
/// </summary>
public sealed record RequirementCheck(RequirementKind Kind, CheckStatus Status, string Value);
