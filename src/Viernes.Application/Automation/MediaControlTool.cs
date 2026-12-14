using Viernes.Application.Tools;
using Viernes.Core.Abstractions;
using Viernes.Core.Automation;
using Viernes.Core.Tools;

namespace Viernes.Application.Automation;

/// <summary>
/// media_control: play, pause, next or previous on whatever is playing (Spotify, YouTube in the browser, any player),
/// through the media session Windows shows next to the volume.
/// </summary>
public sealed class MediaControlTool : IAssistantTool
{
    public const string ActionParameter = "action";

    private static readonly Dictionary<string, MediaCommand> Actions = new(StringComparer.OrdinalIgnoreCase)
    {
        ["play"] = MediaCommand.Play, ["resume"] = MediaCommand.Play,
        ["pause"] = MediaCommand.Pause, ["stop"] = MediaCommand.Pause,
        ["next"] = MediaCommand.Next, ["skip"] = MediaCommand.Next,
        ["previous"] = MediaCommand.Previous, ["back"] = MediaCommand.Previous,
    };

    private readonly IMediaController media;

    public MediaControlTool(IMediaController media)
    {
        this.media = media ?? throw new ArgumentNullException(nameof(media));
    }

    public ToolDefinition Definition { get; } = ToolSchema.Define(
        "media_control",
        "Pauses, resumes, skips to the next or goes back to the previous song or video that is playing (Spotify, YouTube, any player). Call it for pausa, para, sigue, siguiente canción, anterior.",
        ToolParameter.Text(ActionParameter, "One of: play, pause, next, previous.", 10));

    public ToolReplyMode ReplyMode => ToolReplyMode.Direct;

    public Task<PreparedToolAction> PrepareAsync(ToolArguments arguments, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(arguments);

        if (!Actions.TryGetValue(arguments.GetString(ActionParameter).Trim(), out var command))
        {
            throw new ToolArgumentException(ToolMessages.InvalidArguments);
        }

        return Task.FromResult(new PreparedToolAction(token => SendAsync(command, token)));
    }

    private async Task<ToolResult> SendAsync(MediaCommand command, CancellationToken cancellationToken)
    {
        var outcome = await media.SendAsync(command, cancellationToken).ConfigureAwait(false);

        return outcome switch
        {
            MediaOutcome.Done => ToolResult.Success(ToolMessages.MediaDone(command)),
            MediaOutcome.NoSession => ToolResult.Failure(ToolMessages.NoMediaPlaying),
            _ => ToolResult.Failure(ToolMessages.MediaRefused),
        };
    }
}
