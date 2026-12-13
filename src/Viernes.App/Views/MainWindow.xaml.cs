using System.Windows;
using Viernes.App.Interop;
using Viernes.App.ViewModels;

namespace Viernes.App.Views;

/// <summary>
/// Main window. All behavior lives in <see cref="MainViewModel"/>; this class only wires window events
/// and opens the setup dialog.
/// </summary>
public partial class MainWindow : Window
{
    private readonly MainViewModel viewModel;
    private readonly Func<SetupWindow> createSetupWindow;

    public MainWindow(MainViewModel viewModel, Func<SetupWindow> createSetupWindow)
    {
        ArgumentNullException.ThrowIfNull(viewModel);
        ArgumentNullException.ThrowIfNull(createSetupWindow);
        this.viewModel = viewModel;
        this.createSetupWindow = createSetupWindow;
        InitializeComponent();
        DataContext = viewModel;
        SourceInitialized += (_, _) => DarkTitleBar.Apply(this);
        Loaded += async (_, _) => await viewModel.InitializeCommand.ExecuteAsync(null);
        viewModel.FirstRunSetupRequested += async (_, _) => await ShowSetupAsync();
        viewModel.About.SetupRequested += async (_, _) => await ShowSetupAsync();
        viewModel.About.ExitRequested += (_, _) => Close();
    }

    private async Task ShowSetupAsync()
    {
        var setup = createSetupWindow();
        setup.Owner = this;
        setup.ShowDialog();
        await viewModel.RefreshAfterSetupAsync();
    }
}
