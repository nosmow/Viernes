using Viernes.Application.Tools;
using Viernes.Core.Abstractions;
using Viernes.Core.Tools;

namespace Viernes.Application.Automation;

/// <summary>
/// mute_volume: mutes or unmutes the default speaker.
/// </summary>
public sealed class MuteVolumeTool : IAssistantTool
{
    private const string MutedParameter = "muted";
    private readonly IVolumeControl volume;

    public MuteVolumeTool(IVolumeControl volume)
    {
        this.volume = volume ?? throw new ArgumentNullException(nameof(volume));
    }

    public ToolDefinition Definition { get; } = ToolSchema.Define(
        "mute_volume",
        "Mutes or unmutes the system sound.",
        ToolParameter.Flag(MutedParameter, "true to mute, false to unmute."));

    public ToolReplyMode ReplyMode => ToolReplyMode.Direct;

    public Task<PreparedToolAction> PrepareAsync(ToolArguments arguments, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(arguments);
        var muted = arguments.GetBoolean(MutedParameter);

        return VolumeAction.Prepare(() =>
        {
            volume.SetMuted(muted);
            return ToolResult.Success(muted ? ToolMessages.Muted : ToolMessages.Unmuted);
        });
    }
}
