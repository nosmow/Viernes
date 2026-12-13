using System.Windows;

namespace Viernes.App.Presentation;

/// <summary>
/// <see cref="IConfirmDialog"/> with a standard Windows message box; "No" is the default button.
/// </summary>
internal sealed class MessageBoxConfirmDialog : IConfirmDialog
{
    public bool Confirm(string message) =>
        MessageBox.Show(message, "VIERNES", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No)
            == MessageBoxResult.Yes;
}
