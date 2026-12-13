namespace Viernes.Core.LanguageModel;

/// <summary>
/// Model settings the user can change from the interface without editing configuration files.
/// </summary>
/// <param name="KeepAlive">How long the model stays loaded after an answer, in Ollama's format ("10m"; "0" frees it at once).</param>
public sealed record ModelPreferences(string Model, double Temperature, string KeepAlive = "10m");
