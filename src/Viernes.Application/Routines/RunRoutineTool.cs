using Viernes.Application.Tools;
using Viernes.Core.Abstractions;
using Viernes.Core.Tools;

namespace Viernes.Application.Routines;

/// <summary>
/// run_routine: repeats a saved routine without asking the model again. Its steps are handed to
/// <see cref="ToolCallExecutor"/> as follow-ups, so each one is checked and confirmed like a fresh request.
/// </summary>
public sealed class RunRoutineTool : IAssistantTool
{
    private readonly RoutineBook book;

    public RunRoutineTool(RoutineBook book)
    {
        this.book = book ?? throw new ArgumentNullException(nameof(book));
    }

    public ToolDefinition Definition { get; } = ToolSchema.Define(
        "run_routine",
        "Runs a routine the user saved before, by its name, e.g. when the user says ejecuta, activa or haz la rutina modo trabajo.",
        ToolParameter.Text(SaveRoutineTool.NameParameter, "Routine name as the user said it, e.g. modo trabajo.", RoutineBook.MaxNameLength));

    public ToolReplyMode ReplyMode => ToolReplyMode.Direct;

    public async Task<PreparedToolAction> PrepareAsync(ToolArguments arguments, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(arguments);
        var name = arguments.GetString(SaveRoutineTool.NameParameter).Trim();
        var routine = await book.FindAsync(name, cancellationToken).ConfigureAwait(false)
            ?? throw new ToolArgumentException(RoutineMessages.Unknown(name, await book.AllAsync(cancellationToken).ConfigureAwait(false)));

        // A routine file edited by hand must not smuggle in a tool a routine could never record.
        if (routine.Steps.Count == 0 || !routine.Steps.All(step => RoutineSteps.IsReplayable(step.ToolName)))
        {
            throw new ToolArgumentException(RoutineMessages.Damaged);
        }

        return PreparedToolAction.Immediate(ToolResult.Success(RoutineMessages.Running(routine.Name))) with
        {
            FollowUps = routine.Steps.Select(step => new ToolCall(step.ToolName, step.Arguments)).ToArray(),
        };
    }
}
