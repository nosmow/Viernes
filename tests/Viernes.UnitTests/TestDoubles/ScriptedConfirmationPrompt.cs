using Viernes.Core.Abstractions;
using Viernes.Core.Tools;

namespace Viernes.UnitTests.TestDoubles;

/// <summary>Answers confirmation questions with a fixed reply, or never answers, and records what was asked.</summary>
internal sealed class ScriptedConfirmationPrompt : IConfirmationPrompt
{
    public bool? Answer { get; set; } = true;

    public List<ConfirmationRequest> Requests { get; } = [];

    public async Task<bool> ConfirmAsync(ConfirmationRequest request, CancellationToken cancellationToken)
    {
        Requests.Add(request);

        if (Answer is { } answer)
        {
            return answer;
        }

        await Task.Delay(Timeout.Infinite, cancellationToken);
        return false;
    }
}
