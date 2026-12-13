namespace Viernes.Core.LanguageModel;

/// <summary>
/// Model settings the user can change from the interface without editing configuration files.
/// </summary>
public sealed record ModelPreferences(string Model, double Temperature);
