namespace Viernes.Core.Automation;

/// <summary>A command for whatever app is playing media (Spotify, a browser tab, a video player).</summary>
public enum MediaCommand
{
    Play,
    Pause,
    Next,
    Previous,
}

/// <summary>How a media command ended.</summary>
public enum MediaOutcome
{
    Done,

    /// <summary>No app has a media session open.</summary>
    NoSession,

    /// <summary>The app that is playing refused or does not support the command.</summary>
    Refused,
}
