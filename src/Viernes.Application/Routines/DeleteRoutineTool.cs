using Viernes.Application.Tools;
using Viernes.Core.Abstractions;
using Viernes.Core.Tools;

namespace Viernes.Application.Routines;

/// <summary>
/// delete_routine: forgets a saved routine after the user confirms.
/// </summary>
public sealed class DeleteRoutineTool : IAssistantTool
{
    private readonly RoutineBook book;

    public DeleteRoutineTool(RoutineBook book)
    {
        this.book = book ?? throw new ArgumentNullException(nameof(book));
    }

    public ToolDefinition Definition { get; } = ToolSchema.Define(
        "delete_routine",
        "Deletes a routine the user saved before, by its name.",
        ToolParameter.Text(SaveRoutineTool.NameParameter, "Routine name as the user said it, e.g. modo trabajo.", RoutineBook.MaxNameLength));

    public ToolReplyMode ReplyMode => ToolReplyMode.Direct;

    public async Task<PreparedToolAction> PrepareAsync(ToolArguments arguments, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(arguments);
        var name = arguments.GetString(SaveRoutineTool.NameParameter).Trim();
        var routine = await book.FindAsync(name, cancellationToken).ConfigureAwait(false)
            ?? throw new ToolArgumentException(RoutineMessages.Unknown(name, await book.AllAsync(cancellationToken).ConfigureAwait(false)));

        return new PreparedToolAction(async token =>
            await book.DeleteAsync(routine.Name, token).ConfigureAwait(false)
                ? ToolResult.Success(RoutineMessages.Deleted(routine.Name))
                : ToolResult.Failure(RoutineMessages.Unknown(routine.Name, [])))
        {
            ConfirmationQuestion = RoutineMessages.DeleteQuestion(routine.Name),
        };
    }
}
