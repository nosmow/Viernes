using Viernes.Application.Tools;
using Viernes.Core.Abstractions;
using Viernes.Core.Automation;
using Viernes.Core.Tools;

namespace Viernes.Application.Automation;

/// <summary>
/// close_app: asks an allowed, running application to close after the user confirms. It is never killed,
/// so it can still ask to save unsaved work.
/// </summary>
public sealed class CloseApplicationTool : IAssistantTool
{
    private readonly ApplicationCatalog catalog;
    private readonly IApplicationLauncher launcher;

    public CloseApplicationTool(ApplicationCatalog catalog, IApplicationLauncher launcher)
    {
        this.catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
        this.launcher = launcher ?? throw new ArgumentNullException(nameof(launcher));
    }

    public ToolDefinition Definition { get; } = ToolSchema.Define(
        "close_app",
        "Closes a running application from the user's allowed list. Requires user confirmation.",
        ToolParameter.Text(OpenApplicationTool.AppNameParameter, "Application name as the user said it.", OpenApplicationTool.MaxNameLength));

    public ToolReplyMode ReplyMode => ToolReplyMode.Direct;

    public Task<PreparedToolAction> PrepareAsync(ToolArguments arguments, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(arguments);
        var name = arguments.GetString(OpenApplicationTool.AppNameParameter).Trim();
        var application = catalog.Find(name) ?? throw new ToolArgumentException(ToolMessages.AppNotAllowed(name));

        if (!application.CanClose)
        {
            throw new ToolArgumentException(ToolMessages.AppCannotClose(application.Name));
        }

        if (!launcher.IsRunning(application))
        {
            return Task.FromResult(PreparedToolAction.Immediate(ToolResult.Success(ToolMessages.AppNotRunning(application.Name))));
        }

        return Task.FromResult(new PreparedToolAction(token => CloseAsync(application, token))
        {
            ConfirmationQuestion = ToolMessages.CloseQuestion(application.Name),
        });
    }

    private async Task<ToolResult> CloseAsync(AllowedApplication application, CancellationToken cancellationToken)
    {
        var outcome = await launcher.CloseAsync(application, cancellationToken).ConfigureAwait(false);

        return outcome switch
        {
            CloseOutcome.Closed => ToolResult.Success(ToolMessages.AppClosed(application.Name)),
            CloseOutcome.NotRunning => ToolResult.Success(ToolMessages.AppNotRunning(application.Name)),
            CloseOutcome.StillOpen => ToolResult.Failure(ToolMessages.AppStillOpen(application.Name)),
            _ => ToolResult.Failure(ToolMessages.AppNoWindow(application.Name)),
        };
    }
}
