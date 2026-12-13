using Viernes.Application.Tools;
using Viernes.Core.Abstractions;
using Viernes.Core.Tools;

namespace Viernes.Application.Automation;

/// <summary>
/// set_volume: sets the master volume to a percentage and unmutes, because asking for a level means wanting to hear it.
/// </summary>
public sealed class SetVolumeTool : IAssistantTool
{
    private const string LevelParameter = "level";
    private readonly IVolumeControl volume;

    public SetVolumeTool(IVolumeControl volume)
    {
        this.volume = volume ?? throw new ArgumentNullException(nameof(volume));
    }

    public ToolDefinition Definition { get; } = ToolSchema.Define(
        "set_volume",
        "Sets the system volume to a percentage.",
        ToolParameter.Integer(LevelParameter, "Volume percentage from 0 to 100.", 0, 100));

    public ToolReplyMode ReplyMode => ToolReplyMode.Direct;

    public Task<PreparedToolAction> PrepareAsync(ToolArguments arguments, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(arguments);
        var level = arguments.GetInt32(LevelParameter);

        return VolumeAction.Prepare(() =>
        {
            volume.SetVolume(level);
            volume.SetMuted(false);
            return ToolResult.Success(ToolMessages.VolumeSet(level));
        });
    }
}
