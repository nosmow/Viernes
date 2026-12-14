using System.Windows;
using System.Windows.Threading;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Viernes.App.Composition;
using Viernes.App.Configuration;
using Viernes.App.Presentation;
using Viernes.App.Views;
using Viernes.Application.Automation;
using Viernes.Infrastructure.Configuration;

namespace Viernes.App;

/// <summary>
/// Application entry: loads settings (never failing on bad user input), builds the host and shows the main window.
/// </summary>
public partial class App : System.Windows.Application
{
    private IHost? host;
    private ILogger<App>? logger;
    private UserDataPaths? paths;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        paths = UserDataPaths.FromEnvironment();
        var settings = SettingsLoader.Load(paths.SettingsFile);

        host = AppHostFactory.Create(paths, settings);
        logger = host.Services.GetRequiredService<ILogger<App>>();
        DispatcherUnhandledException += OnDispatcherUnhandledException;
        TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;

        StartupLog.Write(logger, settings);
        host.Services.GetRequiredService<ThemeManager>().ApplySaved();
        var catalog = host.Services.GetRequiredService<ApplicationCatalog>();
        _ = Task.Run(catalog.Refresh);
        host.Services.GetRequiredService<ModelLifetime>().PreloadWhenListening(host.Services.GetRequiredService<ViewModels.VoiceViewModel>());
        var window = host.Services.GetRequiredService<MainWindow>();
        MainWindow = window;
        window.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        host?.Services.GetService<ModelLifetime>()?.UnloadBeforeExit();
        var wipeData = host?.Services.GetService<DataWipeRequest>()?.IsRequested == true;
        logger?.LogInformation("VIERNES closed");

        // Disposing the host closes the log file and stops Piper, so their files can be deleted afterwards.
        host?.Dispose();

        if (wipeData && paths is not null && !UserDataCleaner.Wipe(paths))
        {
            MessageBox.Show(
                string.Format(System.Globalization.CultureInfo.CurrentCulture, UserMessages.DataNotFullyDeleted, paths.RootDirectory),
                "VIERNES",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }

        base.OnExit(e);
    }

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        logger?.LogError(e.Exception, "Unhandled UI exception");
        MessageBox.Show(
            string.Format(System.Globalization.CultureInfo.CurrentCulture, UserMessages.UnexpectedError, paths?.LogsDirectory),
            "VIERNES",
            MessageBoxButton.OK,
            MessageBoxImage.Error);
        e.Handled = true;
    }

    private void OnUnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
    {
        logger?.LogError(e.Exception, "Unobserved task exception");
        e.SetObserved();
    }
}
