using Viernes.Application.Tools;
using Viernes.Core.Abstractions;
using Viernes.Core.Automation;
using Viernes.Core.Tools;

namespace Viernes.Application.Automation;

/// <summary>
/// press_keys: presses one keyboard shortcut in an application ("guarda el documento" → Ctrl+S). The model combines it
/// with open_app and type_text. Shortcuts that send, delete or close are confirmed first, and the same applications as
/// type_text are refused.
/// </summary>
public sealed class PressKeysTool : IAssistantTool
{
    public const string KeysParameter = "keys";
    public const int MaxKeysLength = 40;

    private readonly ApplicationCatalog catalog;
    private readonly IApplicationLauncher launcher;
    private readonly ITextTyper typer;

    public PressKeysTool(ApplicationCatalog catalog, IApplicationLauncher launcher, ITextTyper typer)
    {
        this.catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
        this.launcher = launcher ?? throw new ArgumentNullException(nameof(launcher));
        this.typer = typer ?? throw new ArgumentNullException(nameof(typer));
    }

    public ToolDefinition Definition { get; } = ToolSchema.Define(
        "press_keys",
        "Presses one keyboard shortcut in an application. Saving the open document is ctrl+s and needs no file name (guarda el documento, guárdalo). Also ctrl+n new document, enter, f5.",
        ToolParameter.Text(OpenApplicationTool.AppNameParameter, "Application name as the user said it, e.g. bloc de notas, word.", OpenApplicationTool.MaxNameLength),
        ToolParameter.Text(KeysParameter, "Shortcut joined with +, e.g. ctrl+s, ctrl+shift+n, alt+f4, enter. Only ctrl, shift and alt as modifiers.", MaxKeysLength));

    public ToolReplyMode ReplyMode => ToolReplyMode.Direct;

    public Task<PreparedToolAction> PrepareAsync(ToolArguments arguments, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(arguments);
        var name = arguments.GetString(OpenApplicationTool.AppNameParameter).Trim();
        var keys = arguments.GetString(KeysParameter);
        var application = catalog.Find(name) ?? throw new ToolArgumentException(ToolMessages.AppNotAllowed(name));

        if (!KeyboardTargets.Allows(application))
        {
            throw new ToolArgumentException(ToolMessages.CannotPressIn(application.Name));
        }

        var chord = KeyChordParser.Parse(keys) ?? throw new ToolArgumentException(ToolMessages.UnknownShortcut(keys.Trim()));

        return Task.FromResult(new PreparedToolAction(token => PressAsync(application, chord, token))
        {
            ConfirmationQuestion = KeyChordParser.IsRisky(chord) ? ToolMessages.PressQuestion(chord.Display, application.Name) : null,
        });
    }

    private async Task<ToolResult> PressAsync(AllowedApplication application, KeyChord chord, CancellationToken cancellationToken)
    {
        if (!launcher.IsRunning(application))
        {
            launcher.Launch(application);
        }

        var outcome = await typer.PressAsync(application, chord, cancellationToken).ConfigureAwait(false);

        return outcome switch
        {
            TypingOutcome.Typed => ToolResult.Success(ToolMessages.KeysPressed(chord.Display, application.Name)),
            TypingOutcome.NotFocused or TypingOutcome.Interrupted => ToolResult.Failure(ToolMessages.PressNotFocused(application.Name)),
            _ => ToolResult.Failure(ToolMessages.AppNoWindow(application.Name)),
        };
    }
}
