using System.ComponentModel;
using System.Windows;
using Viernes.App.Interop;
using Viernes.App.ViewModels;

namespace Viernes.App.Views;

/// <summary>
/// First-use window. Closing it any way cancels running downloads; only "Terminar" marks setup as completed.
/// </summary>
public partial class SetupWindow : Window
{
    private readonly SetupViewModel viewModel;

    public SetupWindow(SetupViewModel viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);
        this.viewModel = viewModel;
        InitializeComponent();
        DataContext = viewModel;
        SourceInitialized += (_, _) => ThemedTitleBar.Apply(this);
        Loaded += async (_, _) => await viewModel.InitializeCommand.ExecuteAsync(null);
        viewModel.Finished += OnFinished;
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        viewModel.Model.DownloadModelCancelCommand.Execute(null);
        viewModel.Voice.InstallCancelCommand.Execute(null);
        viewModel.Finished -= OnFinished;
        base.OnClosing(e);
    }

    private void OnFinished(object? sender, EventArgs e) => Close();
}
