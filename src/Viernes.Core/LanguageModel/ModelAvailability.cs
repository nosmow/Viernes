namespace Viernes.Core.LanguageModel;

/// <summary>
/// Result of checking whether the configured model can be used right now.
/// </summary>
public enum ModelAvailability
{
    Ready,
    ServiceUnavailable,
    ModelMissing,
}
