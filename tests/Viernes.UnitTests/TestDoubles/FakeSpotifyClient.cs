using Viernes.Core.Abstractions;
using Viernes.Core.Automation;

namespace Viernes.UnitTests.TestDoubles;

/// <summary>Records Spotify requests instead of opening the app.</summary>
internal sealed class FakeSpotifyClient : ISpotifyClient
{
    public List<string> Searches { get; } = [];

    public SpotifyPlayback Playback { get; set; } = SpotifyPlayback.Playing;

    public Task<SpotifyPlayback> PlayAsync(string query, CancellationToken cancellationToken)
    {
        Searches.Add(query);
        return Task.FromResult(Playback);
    }
}
