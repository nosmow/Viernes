using Viernes.Core.Setup;

namespace Viernes.Core.Abstractions;

/// <summary>
/// Downloads a language model through the local model server (Ollama), never from VIERNES itself.
/// </summary>
public interface ILanguageModelInstaller
{
    /// <summary>True when the model server program is installed on this computer, running or not.</summary>
    bool IsServerInstalled();

    /// <exception cref="SetupException">The server is not running or reported an error.</exception>
    /// <exception cref="OperationCanceledException">The user cancelled.</exception>
    Task InstallAsync(string modelName, IProgress<TransferProgress> progress, CancellationToken cancellationToken);
}
