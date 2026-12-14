using System.Windows;
using System.Windows.Threading;
using Viernes.App.Interop;
using Viernes.App.ViewModels;

namespace Viernes.App.Views;

/// <summary>
/// Main window. All behavior lives in <see cref="MainViewModel"/>; this class only wires window events
/// and opens the setup dialog.
/// </summary>
public partial class MainWindow : Window
{
    /// <summary>Width the window grows to when the chat opens, so the conversation gets room beside the face.</summary>
    private const double ChatWindowWidth = 1100;

    private readonly MainViewModel viewModel;
    private readonly Func<SetupWindow> createSetupWindow;
    private (double Before, double Widened)? widthsForChat;

    public MainWindow(MainViewModel viewModel, Func<SetupWindow> createSetupWindow)
    {
        ArgumentNullException.ThrowIfNull(viewModel);
        ArgumentNullException.ThrowIfNull(createSetupWindow);
        this.viewModel = viewModel;
        this.createSetupWindow = createSetupWindow;
        InitializeComponent();
        DataContext = viewModel;
        SourceInitialized += (_, _) => ThemedTitleBar.Apply(this);
        Loaded += async (_, _) => await viewModel.InitializeCommand.ExecuteAsync(null);
        viewModel.FirstRunSetupRequested += async (_, _) => await ShowSetupAsync();
        viewModel.About.SetupRequested += async (_, _) => await ShowSetupAsync();
        viewModel.About.ExitRequested += (_, _) => Close();
        Overlay.Closed += (_, _) => SettingsButton.Focus();
        viewModel.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(MainViewModel.IsChatOpen))
            {
                OnChatToggled();
            }
        };
    }

    /// <summary>An opened chat takes the keyboard, unless the settings overlay holds it.</summary>
    private void OnChatToggled()
    {
        if (viewModel.IsChatOpen)
        {
            WidenForChat();
            if (!viewModel.IsSettingsOpen)
            {
                Dispatcher.BeginInvoke(DispatcherPriority.Input, ChatView.FocusInput);
            }
        }
        else
        {
            RestoreWidthAfterChat();
        }
    }

    /// <summary>Grows a narrow window around its center, kept inside the work area when it is on the main screen.</summary>
    private void WidenForChat()
    {
        if (WindowState != WindowState.Normal || Width >= ChatWindowWidth)
        {
            return;
        }

        var area = SystemParameters.WorkArea;
        var width = Math.Min(ChatWindowWidth, area.Width);
        var left = Left - (width - Width) / 2;
        if (Left >= area.Left && Left < area.Right)
        {
            left = Math.Clamp(left, area.Left, Math.Max(area.Left, area.Right - width));
        }

        widthsForChat = (Width, width);
        Width = width;
        Left = left;
    }

    /// <summary>Shrinks back, around the current center, to the width from before the chat, unless the user resized it.</summary>
    private void RestoreWidthAfterChat()
    {
        if (widthsForChat is { } widths && WindowState == WindowState.Normal && Math.Abs(Width - widths.Widened) < 1)
        {
            Left += (Width - widths.Before) / 2;
            Width = widths.Before;
        }

        widthsForChat = null;
    }

    private async Task ShowSetupAsync()
    {
        var setup = createSetupWindow();
        setup.Owner = this;
        setup.ShowDialog();
        await viewModel.RefreshAfterSetupAsync();
    }
}
