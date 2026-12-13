namespace Viernes.Core.LanguageModel;

/// <summary>
/// Reason a language model request failed, so the UI can show a specific explanation.
/// </summary>
public enum LanguageModelFailure
{
    ServiceUnavailable,
    ModelMissing,
    Timeout,
    InvalidResponse,
    ServerError,
}
