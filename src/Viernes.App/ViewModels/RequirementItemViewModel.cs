using Viernes.Application.Diagnostics;

namespace Viernes.App.ViewModels;

/// <summary>
/// A requirement check formatted for the system status panel.
/// </summary>
public sealed record RequirementItemViewModel(string Label, string Detail, CheckStatus Status, string StatusLabel);
