namespace Viernes.Core.Voice;

/// <summary>
/// Raised when capture, recognition, synthesis or playback fails. Cancellation is reported as <see cref="OperationCanceledException"/>.
/// </summary>
public sealed class VoiceException : Exception
{
    public VoiceException(VoiceFailure failure, string message, Exception? innerException = null)
        : base(message, innerException)
    {
        Failure = failure;
    }

    public VoiceFailure Failure { get; }
}
