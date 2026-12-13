namespace Viernes.Core.Abstractions;

/// <summary>
/// Starts the local model server program (Ollama) when it is installed but not running.
/// </summary>
public interface IModelServerLauncher
{
    /// <summary>Starts the installed server. Returns false when it is not installed or Windows refused to start it.</summary>
    bool TryStart();
}
