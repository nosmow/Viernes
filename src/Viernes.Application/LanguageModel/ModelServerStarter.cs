using Viernes.Core.Abstractions;
using Viernes.Core.LanguageModel;

namespace Viernes.Application.LanguageModel;

/// <summary>
/// Makes sure the local model server answers: when it does not, starts it (if allowed) and waits until it responds
/// or <see cref="StartTimeout"/> passes. Only the server is started; models are never downloaded here.
/// </summary>
public sealed class ModelServerStarter
{
    public static readonly TimeSpan StartTimeout = TimeSpan.FromSeconds(30);

    private static readonly TimeSpan DefaultPollInterval = TimeSpan.FromMilliseconds(500);

    private readonly ILanguageModelService languageModel;
    private readonly IModelServerLauncher launcher;
    private readonly bool startAutomatically;
    private readonly TimeProvider timeProvider;
    private readonly TimeSpan pollInterval;

    public ModelServerStarter(
        ILanguageModelService languageModel,
        IModelServerLauncher launcher,
        bool startAutomatically,
        TimeProvider timeProvider,
        TimeSpan? pollInterval = null)
    {
        this.languageModel = languageModel ?? throw new ArgumentNullException(nameof(languageModel));
        this.launcher = launcher ?? throw new ArgumentNullException(nameof(launcher));
        this.timeProvider = timeProvider ?? throw new ArgumentNullException(nameof(timeProvider));
        this.startAutomatically = startAutomatically;
        this.pollInterval = pollInterval ?? DefaultPollInterval;
    }

    /// <summary>Raised just before the server is started, so the interface can say it is starting.</summary>
    public event EventHandler? Starting;

    /// <returns>The availability after starting and waiting (or right away when no start was needed or allowed).</returns>
    public async Task<ModelAvailability> EnsureRunningAsync(CancellationToken cancellationToken)
    {
        var availability = await languageModel.CheckAvailabilityAsync(cancellationToken).ConfigureAwait(false);

        if (availability != ModelAvailability.ServiceUnavailable || !startAutomatically)
        {
            return availability;
        }

        Starting?.Invoke(this, EventArgs.Empty);

        if (!launcher.TryStart())
        {
            return availability;
        }

        var deadline = timeProvider.GetUtcNow() + StartTimeout;

        while (availability == ModelAvailability.ServiceUnavailable && timeProvider.GetUtcNow() < deadline)
        {
            await Task.Delay(pollInterval, timeProvider, cancellationToken).ConfigureAwait(false);
            availability = await languageModel.CheckAvailabilityAsync(cancellationToken).ConfigureAwait(false);
        }

        return availability;
    }
}
