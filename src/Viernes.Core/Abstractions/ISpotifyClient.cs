using Viernes.Core.Automation;

namespace Viernes.Core.Abstractions;

/// <summary>
/// Plays music in the Spotify desktop app by searching for it and pressing Play on the top result.
/// Only the search words are passed to Spotify, already escaped.
/// </summary>
public interface ISpotifyClient
{
    /// <exception cref="InvalidOperationException">Windows could not open Spotify.</exception>
    Task<SpotifyPlayback> PlayAsync(string query, CancellationToken cancellationToken);
}
