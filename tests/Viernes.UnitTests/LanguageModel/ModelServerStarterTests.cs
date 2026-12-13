using Viernes.Application.LanguageModel;
using Viernes.Core.Abstractions;
using Viernes.Core.LanguageModel;
using Viernes.UnitTests.TestDoubles;

namespace Viernes.UnitTests.LanguageModel;

public sealed class ModelServerStarterTests
{
    private static readonly TimeSpan FastPoll = TimeSpan.FromMilliseconds(1);

    [Fact]
    public async Task ServerDown_StartsItAndWaitsUntilItAnswers()
    {
        var model = new ScriptedLanguageModel { Availability = ModelAvailability.ServiceUnavailable };
        var launcher = new FakeLauncher(onStart: () => model.Availability = ModelAvailability.Ready);
        var starter = new ModelServerStarter(model, launcher, startAutomatically: true, TimeProvider.System, FastPoll);
        var startingRaised = false;
        starter.Starting += (_, _) => startingRaised = true;

        var availability = await starter.EnsureRunningAsync(TestContext.Current.CancellationToken);

        Assert.Equal(ModelAvailability.Ready, availability);
        Assert.Equal(1, launcher.Starts);
        Assert.True(startingRaised);
    }

    [Theory]
    [InlineData(ModelAvailability.Ready, true)]
    [InlineData(ModelAvailability.ModelMissing, true)]
    [InlineData(ModelAvailability.ServiceUnavailable, false)]
    public async Task NoStart_WhenRunningOrDisabled(ModelAvailability current, bool enabled)
    {
        var model = new ScriptedLanguageModel { Availability = current };
        var launcher = new FakeLauncher(onStart: () => { });
        var starter = new ModelServerStarter(model, launcher, enabled, TimeProvider.System, FastPoll);

        Assert.Equal(current, await starter.EnsureRunningAsync(TestContext.Current.CancellationToken));
        Assert.Equal(0, launcher.Starts);
    }

    [Fact]
    public async Task NotInstalled_ReturnsUnavailableWithoutWaiting()
    {
        var model = new ScriptedLanguageModel { Availability = ModelAvailability.ServiceUnavailable };
        var launcher = new FakeLauncher(onStart: () => { }, result: false);
        var starter = new ModelServerStarter(model, launcher, startAutomatically: true, new ManualTimeProvider(), FastPoll);

        Assert.Equal(ModelAvailability.ServiceUnavailable, await starter.EnsureRunningAsync(TestContext.Current.CancellationToken));
        Assert.Equal(1, launcher.Starts);
    }

    private sealed class FakeLauncher(Action onStart, bool result = true) : IModelServerLauncher
    {
        public int Starts { get; private set; }

        public bool TryStart()
        {
            Starts++;
            onStart();
            return result;
        }
    }
}
