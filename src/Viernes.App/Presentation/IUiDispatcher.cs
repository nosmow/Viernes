namespace Viernes.App.Presentation;

/// <summary>
/// Queues work on the user interface thread, so background callbacks can update bound properties safely.
/// </summary>
public interface IUiDispatcher
{
    void Post(Action action);
}
