using Velopack;

namespace Viernes.App;

/// <summary>
/// Entry point. Velopack must run first: during install, update or uninstall it handles its hook and exits
/// before any window opens. In a normal start it returns immediately.
/// </summary>
internal static class Program
{
    [STAThread]
    private static void Main()
    {
        VelopackApp.Build().Run();
        var app = new App();
        app.InitializeComponent();
        app.Run();
    }
}
