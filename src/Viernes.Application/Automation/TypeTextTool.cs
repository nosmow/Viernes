using Viernes.Application.Tools;
using Viernes.Core.Abstractions;
using Viernes.Core.Automation;
using Viernes.Core.Tools;

namespace Viernes.Application.Automation;

/// <summary>
/// type_text: opens an application if needed and types one line of text into it. Enter is never pressed
/// (control characters are rejected), and <see cref="KeyboardTargets"/> refuses consoles, system tools and VIERNES
/// itself, so typed text can never run as a command.
/// </summary>
public sealed class TypeTextTool : IAssistantTool
{
    public const string TextParameter = "text";
    public const int MaxTextLength = 500;

    private readonly ApplicationCatalog catalog;
    private readonly IApplicationLauncher launcher;
    private readonly ITextTyper typer;

    public TypeTextTool(ApplicationCatalog catalog, IApplicationLauncher launcher, ITextTyper typer)
    {
        this.catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
        this.launcher = launcher ?? throw new ArgumentNullException(nameof(launcher));
        this.typer = typer ?? throw new ArgumentNullException(nameof(typer));
    }

    public ToolDefinition Definition { get; } = ToolSchema.Define(
        "type_text",
        "Opens an application if needed and types text into it. Use it instead of open_app when the user also wants something written.",
        ToolParameter.Text(OpenApplicationTool.AppNameParameter, "Application name as the user said it, e.g. bloc de notas, word.", OpenApplicationTool.MaxNameLength),
        ToolParameter.Text(TextParameter, "Exact text to write, in one line.", MaxTextLength));

    public ToolReplyMode ReplyMode => ToolReplyMode.Direct;

    public Task<PreparedToolAction> PrepareAsync(ToolArguments arguments, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(arguments);
        var name = arguments.GetString(OpenApplicationTool.AppNameParameter).Trim();
        var text = arguments.GetString(TextParameter);
        var application = catalog.Find(name) ?? throw new ToolArgumentException(ToolMessages.AppNotAllowed(name));

        if (!KeyboardTargets.Allows(application))
        {
            throw new ToolArgumentException(ToolMessages.CannotTypeIn(application.Name));
        }

        if (string.IsNullOrWhiteSpace(text))
        {
            throw new ToolArgumentException(ToolMessages.NothingToType);
        }

        return Task.FromResult(new PreparedToolAction(token => TypeAsync(application, text, token)));
    }

    private async Task<ToolResult> TypeAsync(AllowedApplication application, string text, CancellationToken cancellationToken)
    {
        if (!launcher.IsRunning(application))
        {
            launcher.Launch(application);
        }

        var outcome = await typer.TypeAsync(application, text, cancellationToken).ConfigureAwait(false);

        return outcome switch
        {
            TypingOutcome.Typed => ToolResult.Success(ToolMessages.TextTyped(application.Name)),
            TypingOutcome.Interrupted => ToolResult.Failure(ToolMessages.TypingInterrupted(application.Name)),
            TypingOutcome.NotFocused => ToolResult.Failure(ToolMessages.TypingNotFocused(application.Name)),
            _ => ToolResult.Failure(ToolMessages.AppNoWindow(application.Name)),
        };
    }
}
