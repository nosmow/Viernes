using Viernes.Application.Tools;
using Viernes.Core.Abstractions;
using Viernes.Core.Tools;

namespace Viernes.Application.Routines;

/// <summary>
/// list_routines: says which routines the user saved.
/// </summary>
public sealed class ListRoutinesTool : IAssistantTool
{
    private readonly RoutineBook book;

    public ListRoutinesTool(RoutineBook book)
    {
        this.book = book ?? throw new ArgumentNullException(nameof(book));
    }

    public ToolDefinition Definition { get; } = ToolSchema.Define("list_routines", "Tells which routines the user has saved.");

    public ToolReplyMode ReplyMode => ToolReplyMode.Direct;

    public async Task<PreparedToolAction> PrepareAsync(ToolArguments arguments, CancellationToken cancellationToken)
    {
        var routines = await book.AllAsync(cancellationToken).ConfigureAwait(false);
        return PreparedToolAction.Immediate(ToolResult.Success(
            routines.Count == 0 ? RoutineMessages.NoRoutines : RoutineMessages.List(routines)));
    }
}
