using Viernes.Application.Tools;
using Viernes.Core.Abstractions;
using Viernes.Core.Tools;

namespace Viernes.Application.Automation;

/// <summary>
/// open_app: opens an installed or listed application. The model only gives a name; the program comes from settings or the Start menu.
/// </summary>
public sealed class OpenApplicationTool : IAssistantTool
{
    public const string AppNameParameter = "app_name";
    public const int MaxNameLength = 60;
    private readonly ApplicationCatalog catalog;
    private readonly IApplicationLauncher launcher;

    public OpenApplicationTool(ApplicationCatalog catalog, IApplicationLauncher launcher)
    {
        this.catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
        this.launcher = launcher ?? throw new ArgumentNullException(nameof(launcher));
    }

    public ToolDefinition Definition { get; } = ToolSchema.Define(
        "open_app",
        "Opens an application and does nothing else. If the user also wants a song played, text written or a key pressed, call that tool instead or as well (play_on_spotify and type_text open the app themselves).",
        ToolParameter.Text(AppNameParameter, "Application name as the user said it, e.g. bloc de notas, spotify, chrome.", MaxNameLength));

    public ToolReplyMode ReplyMode => ToolReplyMode.Direct;

    public Task<PreparedToolAction> PrepareAsync(ToolArguments arguments, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(arguments);
        var name = arguments.GetString(AppNameParameter).Trim();
        var application = catalog.Find(name) ?? throw new ToolArgumentException(ToolMessages.AppNotAllowed(name));

        return Task.FromResult(new PreparedToolAction(_ =>
        {
            launcher.Launch(application);
            return Task.FromResult(ToolResult.Success(ToolMessages.AppOpened(application.Name)));
        }));
    }
}
