namespace Viernes.App.Views;

/// <summary>
/// Conversation history and keyboard input, bound to <see cref="ViewModels.ChatViewModel"/>.
/// </summary>
public partial class ChatPanel
{
    public ChatPanel()
    {
        InitializeComponent();
    }

    /// <summary>Puts the keyboard in the message box.</summary>
    public void FocusInput() => InputBox.Focus();
}
