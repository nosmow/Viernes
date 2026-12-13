namespace Viernes.Core.Abstractions;

/// <summary>
/// Finds the top video for a search so it can be opened directly. Only a video id comes back; page content never does.
/// </summary>
public interface IVideoFinder
{
    /// <returns>The id of the first result, or null when nothing was found or the site could not be reached.</returns>
    Task<string?> FindFirstVideoIdAsync(string query, CancellationToken cancellationToken);
}
