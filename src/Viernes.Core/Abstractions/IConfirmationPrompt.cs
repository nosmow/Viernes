using Viernes.Core.Tools;

namespace Viernes.Core.Abstractions;

/// <summary>
/// Asks the user to accept or reject a sensitive action.
/// </summary>
public interface IConfirmationPrompt
{
    /// <summary>True only when the user said yes; no answer, timeout or anything else is a no.</summary>
    Task<bool> ConfirmAsync(ConfirmationRequest request, CancellationToken cancellationToken);
}
