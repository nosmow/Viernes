namespace Viernes.Core.Setup;

/// <summary>
/// Why a download or installation step failed; each value maps to a clear message for the user.
/// </summary>
public enum SetupFailure
{
    Network,
    HostNotAllowed,
    HashMismatch,
    NotEnoughSpace,
    InvalidArchive,
    WriteFailed,
    OllamaUnavailable,
    ModelPullFailed,
}
