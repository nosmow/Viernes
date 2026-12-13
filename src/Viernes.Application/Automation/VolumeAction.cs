using Viernes.Application.Tools;
using Viernes.Core.Tools;

namespace Viernes.Application.Automation;

/// <summary>
/// Wraps a volume change so a missing speaker becomes a clear answer instead of a generic error.
/// </summary>
internal static class VolumeAction
{
    public static Task<PreparedToolAction> Prepare(Func<ToolResult> change) =>
        Task.FromResult(new PreparedToolAction(_ =>
        {
            try
            {
                return Task.FromResult(change());
            }
            catch (InvalidOperationException)
            {
                return Task.FromResult(ToolResult.Failure(ToolMessages.NoSpeaker));
            }
        }));
}
