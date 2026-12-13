namespace Viernes.Core.Setup;

/// <summary>
/// A setup step failed for a known reason. Partial files are already removed when it is thrown.
/// </summary>
public sealed class SetupException : Exception
{
    public SetupException()
    {
    }

    public SetupException(string message)
        : base(message)
    {
    }

    public SetupException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    public SetupException(SetupFailure failure, string message, Exception? innerException = null)
        : base(message, innerException)
    {
        Failure = failure;
    }

    public SetupFailure Failure { get; }
}
