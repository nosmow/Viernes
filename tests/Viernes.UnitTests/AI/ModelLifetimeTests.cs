using Microsoft.Extensions.Logging.Abstractions;
using Viernes.App.Composition;
using Viernes.Core.Abstractions;
using Viernes.Infrastructure.AI.Ollama;

namespace Viernes.UnitTests.AI;

public sealed class ModelLifetimeTests
{
    [Theory]
    [InlineData(true, 1)]
    [InlineData(false, 0)]
    public void UnloadBeforeExit_FollowsTheSetting(bool unloadOnExit, int expectedCalls)
    {
        var residency = new CountingResidency();

        Create(residency, new OllamaOptions { UnloadOnExit = unloadOnExit }).UnloadBeforeExit();

        Assert.Equal(expectedCalls, residency.Unloads);
    }

    [Fact]
    public void UnloadBeforeExit_NeverHangsWhenOllamaDoesNotAnswer()
    {
        var residency = new CountingResidency { Hang = true };
        var watch = System.Diagnostics.Stopwatch.StartNew();

        Create(residency, new OllamaOptions()).UnloadBeforeExit();

        Assert.True(watch.Elapsed < TimeSpan.FromSeconds(6));
    }

    private static ModelLifetime Create(IModelResidency residency, OllamaOptions options) =>
        new(residency, options, NullLogger<ModelLifetime>.Instance);

    private sealed class CountingResidency : IModelResidency
    {
        public int Unloads { get; private set; }

        public bool Hang { get; init; }

        public Task<bool> PreloadAsync(CancellationToken cancellationToken) => Task.FromResult(true);

        public async Task<bool> UnloadAsync(CancellationToken cancellationToken)
        {
            Unloads++;

            if (Hang)
            {
                await Task.Delay(Timeout.Infinite, CancellationToken.None);
            }

            return true;
        }
    }
}
