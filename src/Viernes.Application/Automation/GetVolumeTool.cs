using Viernes.Application.Tools;
using Viernes.Core.Abstractions;
using Viernes.Core.Tools;

namespace Viernes.Application.Automation;

/// <summary>
/// get_volume: tells the current master volume and whether sound is muted.
/// </summary>
public sealed class GetVolumeTool : IAssistantTool
{
    private readonly IVolumeControl volume;

    public GetVolumeTool(IVolumeControl volume)
    {
        this.volume = volume ?? throw new ArgumentNullException(nameof(volume));
    }

    public ToolDefinition Definition { get; } = ToolSchema.Define("get_volume", "Tells the current system volume and whether it is muted.");

    // The answer is a single fact, so it is given as is instead of asking the model again.
    public ToolReplyMode ReplyMode => ToolReplyMode.Direct;

    public Task<PreparedToolAction> PrepareAsync(ToolArguments arguments, CancellationToken cancellationToken) =>
        VolumeAction.Prepare(() =>
        {
            var state = volume.GetVolume();
            return ToolResult.Success(ToolMessages.VolumeIs(state.Percent, state.IsMuted));
        });
}
