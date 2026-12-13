using Viernes.Core.Tools;

namespace Viernes.Core.Abstractions;

/// <summary>
/// One authorized action or query the language model may request. It never runs commands built by the model.
/// </summary>
public interface IAssistantTool
{
    ToolDefinition Definition { get; }

    ToolReplyMode ReplyMode { get; }

    /// <summary>
    /// Checks the meaning of arguments that already match the schema (allow lists, URLs, current state)
    /// and returns the action to run. Nothing is changed yet.
    /// </summary>
    /// <exception cref="ToolArgumentException">The arguments are not acceptable.</exception>
    Task<PreparedToolAction> PrepareAsync(ToolArguments arguments, CancellationToken cancellationToken);
}
