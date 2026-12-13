using Viernes.Application.Tools;
using Viernes.Core.Abstractions;
using Viernes.Core.Tools;

namespace Viernes.Application.Automation;

/// <summary>
/// change_volume: raises or lowers the master volume by some points ("sube el volumen"), kept within 0-100.
/// </summary>
public sealed class ChangeVolumeTool : IAssistantTool
{
    public const int MaxStep = 100;
    private const string StepParameter = "step";
    private readonly IVolumeControl volume;

    public ChangeVolumeTool(IVolumeControl volume)
    {
        this.volume = volume ?? throw new ArgumentNullException(nameof(volume));
    }

    public ToolDefinition Definition { get; } = ToolSchema.Define(
        "change_volume",
        "Raises or lowers the system volume relative to its current level. Use 10 or -10 when the user gives no amount.",
        ToolParameter.Integer(StepParameter, "Percentage points: positive to raise, negative to lower.", -MaxStep, MaxStep));

    public ToolReplyMode ReplyMode => ToolReplyMode.Direct;

    public Task<PreparedToolAction> PrepareAsync(ToolArguments arguments, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(arguments);
        var step = arguments.GetInt32(StepParameter);

        if (step == 0)
        {
            throw new ToolArgumentException(ToolMessages.InvalidArguments);
        }

        return VolumeAction.Prepare(() =>
        {
            var level = Math.Clamp(volume.GetVolume().Percent + step, 0, 100);
            volume.SetVolume(level);
            volume.SetMuted(false);
            return ToolResult.Success(step > 0 ? ToolMessages.VolumeRaised(level) : ToolMessages.VolumeLowered(level));
        });
    }
}
