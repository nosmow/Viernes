namespace Viernes.Core.Abstractions;

/// <summary>
/// Controls when the language model occupies memory: loading it before it is needed and freeing it when it is not.
/// Both operations are best effort; a failure only means the model loads on the next request or stays until it expires.
/// </summary>
public interface IModelResidency
{
    /// <summary>Loads the current model so the first answer does not wait for it. Returns false if it could not.</summary>
    Task<bool> PreloadAsync(CancellationToken cancellationToken);

    /// <summary>Frees the memory (RAM and GPU) of the current model at once. Returns false if it could not.</summary>
    Task<bool> UnloadAsync(CancellationToken cancellationToken);
}
