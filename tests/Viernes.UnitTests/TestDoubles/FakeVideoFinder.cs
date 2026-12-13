using Viernes.Core.Abstractions;

namespace Viernes.UnitTests.TestDoubles;

/// <summary>Returns a scripted video id instead of reading YouTube.</summary>
internal sealed class FakeVideoFinder : IVideoFinder
{
    public string? VideoId { get; set; }

    public List<string> Queries { get; } = [];

    public Task<string?> FindFirstVideoIdAsync(string query, CancellationToken cancellationToken)
    {
        Queries.Add(query);
        return Task.FromResult(VideoId);
    }
}
