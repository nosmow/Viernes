namespace Viernes.App.Presentation;

/// <summary>
/// Asks the user a yes/no question before an action that cannot be undone.
/// </summary>
public interface IConfirmDialog
{
    bool Confirm(string message);
}
