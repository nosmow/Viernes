using Viernes.Application.Tools;
using Viernes.Core.Abstractions;
using Viernes.Core.Routines;
using Viernes.Core.Tools;

namespace Viernes.Application.Routines;

/// <summary>
/// save_routine: turns the actions VIERNES just did into a routine with a name ("guarda esto como modo trabajo").
/// The steps are read back and confirmed before anything is stored.
/// </summary>
public sealed class SaveRoutineTool : IAssistantTool
{
    public const string NameParameter = "name";

    private readonly RoutineBook book;
    private readonly RecentActions recent;

    public SaveRoutineTool(RoutineBook book, RecentActions recent)
    {
        this.book = book ?? throw new ArgumentNullException(nameof(book));
        this.recent = recent ?? throw new ArgumentNullException(nameof(recent));
    }

    public ToolDefinition Definition { get; } = ToolSchema.Define(
        "save_routine",
        "Remembers the actions you already did in this conversation as a routine with a name the user gives (\"esto como modo trabajo\"). You already know the actions: never ask which. Not for saving documents.",
        ToolParameter.Text(NameParameter, "Short routine name as the user said it, e.g. modo trabajo.", RoutineBook.MaxNameLength));

    public ToolReplyMode ReplyMode => ToolReplyMode.Direct;

    public async Task<PreparedToolAction> PrepareAsync(ToolArguments arguments, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(arguments);
        var name = arguments.GetString(NameParameter).Trim();

        if (RoutineBook.Key(name).Length == 0)
        {
            throw new ToolArgumentException(RoutineMessages.NoName);
        }

        var steps = recent.Snapshot();

        if (steps.Count == 0)
        {
            throw new ToolArgumentException(RoutineMessages.NothingToSave);
        }

        var replacing = await book.FindAsync(name, cancellationToken).ConfigureAwait(false) is not null;

        if (!replacing && (await book.AllAsync(cancellationToken).ConfigureAwait(false)).Count >= RoutineBook.MaxRoutines)
        {
            throw new ToolArgumentException(RoutineMessages.Full);
        }

        var routine = new Routine(name, steps.Select(step => new RoutineStep(step.Name, step.Arguments)).ToArray());

        return new PreparedToolAction(token => SaveAsync(routine, token))
        {
            ConfirmationQuestion = RoutineMessages.SaveQuestion(name, steps.Select(RoutineSteps.Describe), replacing),
        };
    }

    private async Task<ToolResult> SaveAsync(Routine routine, CancellationToken cancellationToken)
    {
        if (!await book.SaveAsync(routine, cancellationToken).ConfigureAwait(false))
        {
            return ToolResult.Failure(RoutineMessages.Full);
        }

        recent.Clear();
        return ToolResult.Success(RoutineMessages.Saved(routine.Name));
    }
}
