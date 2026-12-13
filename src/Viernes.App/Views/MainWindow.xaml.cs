using System.Windows;
using Viernes.App.Interop;
using Viernes.App.ViewModels;

namespace Viernes.App.Views;

/// <summary>
/// Main window. All behavior lives in <see cref="MainViewModel"/>; this class only wires window events.
/// </summary>
public partial class MainWindow : Window
{
    public MainWindow(MainViewModel viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);
        InitializeComponent();
        DataContext = viewModel;
        SourceInitialized += (_, _) => DarkTitleBar.Apply(this);
        Loaded += async (_, _) => await viewModel.InitializeCommand.ExecuteAsync(null);
    }
}
