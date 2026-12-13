namespace Viernes.Core.Tools;

/// <summary>
/// Who words the answer after a tool runs.
/// </summary>
public enum ToolReplyMode
{
    /// <summary>The tool's own message is the answer, so no second model call is needed (actions).</summary>
    Direct,

    /// <summary>The tool's message is data the model turns into the answer (queries).</summary>
    ModelSummarizes,
}
