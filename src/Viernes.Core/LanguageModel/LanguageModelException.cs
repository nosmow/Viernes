namespace Viernes.Core.LanguageModel;

/// <summary>
/// Raised when the language model cannot answer. Caller cancellation is reported as <see cref="OperationCanceledException"/> instead.
/// </summary>
public sealed class LanguageModelException : Exception
{
    public LanguageModelException(LanguageModelFailure failure, string message, Exception? innerException = null)
        : base(message, innerException)
    {
        Failure = failure;
    }

    public LanguageModelFailure Failure { get; }
}
