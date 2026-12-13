using System.ComponentModel;
using System.Runtime.InteropServices;
using Viernes.Application.Automation;
using Viernes.Core.Abstractions;
using Viernes.Core.Tools;

namespace Viernes.Application.Tools;

/// <summary>
/// Runs a tool call requested by the model: known tool → schema check → meaning check → confirmation when sensitive
/// → execution with a time limit. Every step that fails becomes a Spanish result instead of an exception.
/// </summary>
public sealed class ToolCallExecutor
{
    private readonly ToolRegistry registry;
    private readonly IConfirmationPrompt confirmation;
    private readonly TimeSpan confirmationTimeout;
    private readonly TimeSpan toolTimeout;
    private readonly TimeProvider timeProvider;

    public ToolCallExecutor(ToolRegistry registry, IConfirmationPrompt confirmation, AutomationOptions options, TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(options);
        this.registry = registry ?? throw new ArgumentNullException(nameof(registry));
        this.confirmation = confirmation ?? throw new ArgumentNullException(nameof(confirmation));
        this.timeProvider = timeProvider ?? throw new ArgumentNullException(nameof(timeProvider));
        confirmationTimeout = TimeSpan.FromSeconds(options.ConfirmationTimeoutSeconds);
        toolTimeout = TimeSpan.FromSeconds(options.ToolTimeoutSeconds);
        MaxRounds = options.MaxToolRounds;
        MaxCallsPerRound = options.MaxToolCallsPerRound;
    }

    public IReadOnlyList<ToolDefinition> Definitions => registry.Definitions;

    /// <summary>Model calls per turn that may request tools.</summary>
    public int MaxRounds { get; }

    /// <summary>Calls run from one model answer.</summary>
    public int MaxCallsPerRound { get; }

    /// <summary>Raised after every call, on the thread that ran it.</summary>
    public event EventHandler<ToolActivity>? ToolExecuted;

    /// <exception cref="OperationCanceledException">The turn was cancelled.</exception>
    public async Task<ToolOutcome> ExecuteAsync(ToolCall call, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(call);
        var started = timeProvider.GetTimestamp();
        var (outcome, status, detail) = await RunAsync(call, cancellationToken).ConfigureAwait(false);
        ToolExecuted?.Invoke(this, new ToolActivity(LoggedName(call), status, timeProvider.GetElapsedTime(started), detail));
        return outcome;
    }

    /// <summary>Refuses a call without running it, because the answer asked for too many actions.</summary>
    public ToolOutcome Skip(ToolCall call)
    {
        ArgumentNullException.ThrowIfNull(call);
        ToolExecuted?.Invoke(this, new ToolActivity(LoggedName(call), ToolActivityStatus.Skipped, TimeSpan.Zero, "Too many calls in one answer."));
        return Failed(call.Name, ToolMessages.TooManyActions(MaxCallsPerRound));
    }

    private async Task<(ToolOutcome Outcome, ToolActivityStatus Status, string? Detail)> RunAsync(
        ToolCall call,
        CancellationToken cancellationToken)
    {
        if (registry.Find(call.Name) is not { } tool)
        {
            return (Failed(call.Name, ToolMessages.UnknownTool), ToolActivityStatus.UnknownTool, null);
        }

        if (ToolArgumentValidator.Validate(tool.Definition, call.Arguments) is { } problem)
        {
            return (Failed(call.Name, problem.UserMessage), ToolActivityStatus.InvalidArguments, problem.Detail);
        }

        try
        {
            var action = await WithTimeLimitAsync(
                token => tool.PrepareAsync(new ToolArguments(call.Arguments), token),
                cancellationToken).ConfigureAwait(false);

            if (action.ConfirmationQuestion is { } question && !await ConfirmAsync(call.Name, question, cancellationToken).ConfigureAwait(false))
            {
                return (Failed(call.Name, ToolMessages.Declined), ToolActivityStatus.Declined, null);
            }

            var result = await WithTimeLimitAsync(action.RunAsync, cancellationToken).ConfigureAwait(false);
            var status = result.Succeeded ? ToolActivityStatus.Succeeded : ToolActivityStatus.Failed;
            return (new ToolOutcome(call.Name, result, tool.ReplyMode), status, null);
        }
        catch (ToolArgumentException exception)
        {
            return (Failed(call.Name, exception.Message), ToolActivityStatus.InvalidArguments, "Rejected by the tool.");
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return (Failed(call.Name, ToolMessages.TimedOut), ToolActivityStatus.TimedOut, null);
        }
        catch (Exception exception) when (exception is InvalidOperationException or Win32Exception or COMException
            or UnauthorizedAccessException or IOException)
        {
            return (Failed(call.Name, ToolMessages.ActionFailed), ToolActivityStatus.Failed, exception.Message);
        }
    }

    private async Task<T> WithTimeLimitAsync<T>(Func<CancellationToken, Task<T>> operation, CancellationToken cancellationToken)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limit.CancelAfter(toolTimeout);
        return await operation(limit.Token).ConfigureAwait(false);
    }

    private async Task<bool> ConfirmAsync(string toolName, string question, CancellationToken cancellationToken)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limit.CancelAfter(confirmationTimeout);

        try
        {
            return await confirmation.ConfirmAsync(new ConfirmationRequest(toolName, question), limit.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return false;
        }
    }

    private string LoggedName(ToolCall call) => registry.Find(call.Name) is null ? ToolActivity.UnknownToolName : call.Name;

    // A refused or failed call is answered directly: the model must not reword or retry it.
    private static ToolOutcome Failed(string toolName, string message) =>
        new(toolName, ToolResult.Failure(message), ToolReplyMode.Direct);
}
