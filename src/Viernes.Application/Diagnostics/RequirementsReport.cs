using Viernes.Core.LanguageModel;

namespace Viernes.Application.Diagnostics;

/// <summary>
/// All requirement checks plus the detailed state of the language model, so the UI can explain how to fix it.
/// </summary>
public sealed record RequirementsReport(
    IReadOnlyList<RequirementCheck> Checks,
    ModelAvailability ModelAvailability,
    string ModelName);
