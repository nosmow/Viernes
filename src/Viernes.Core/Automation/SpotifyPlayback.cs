namespace Viernes.Core.Automation;

/// <summary>How a request to play something in Spotify ended.</summary>
public enum SpotifyPlayback
{
    /// <summary>Play was pressed on the top search result.</summary>
    Playing,

    /// <summary>The search is open, but its results did not appear in time to press Play.</summary>
    Searched,
}
