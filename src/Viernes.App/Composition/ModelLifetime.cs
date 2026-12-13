using System.ComponentModel;
using System.Diagnostics;
using Microsoft.Extensions.Logging;
using Viernes.App.ViewModels;
using Viernes.Core.Abstractions;
using Viernes.Infrastructure.AI.Ollama;

namespace Viernes.App.Composition;

/// <summary>
/// Decides when the language model takes memory: optionally loaded as soon as the microphone is switched on,
/// and freed when VIERNES closes so the GPU memory is not held for the rest of the keep-alive time.
/// </summary>
internal sealed class ModelLifetime
{
    private static readonly TimeSpan ExitUnloadLimit = TimeSpan.FromSeconds(3);
    private readonly IModelResidency residency;
    private readonly OllamaOptions options;
    private readonly ILogger<ModelLifetime> logger;

    public ModelLifetime(IModelResidency residency, OllamaOptions options, ILogger<ModelLifetime> logger)
    {
        this.residency = residency;
        this.options = options;
        this.logger = logger;
    }

    public void PreloadWhenListening(VoiceViewModel voice)
    {
        if (!options.PreloadWithMicrophone)
        {
            return;
        }

        voice.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(VoiceViewModel.IsListening) && voice.IsListening)
            {
                _ = PreloadAsync();
            }
        };
    }

    public async Task PreloadAsync()
    {
        var watch = Stopwatch.StartNew();
        var loaded = await residency.PreloadAsync(CancellationToken.None).ConfigureAwait(false);
        logger.LogInformation("Language model preload {Outcome} in {DurationMs} ms", loaded ? "succeeded" : "failed", watch.ElapsedMilliseconds);
    }

    /// <summary>Runs on exit; waits at most a few seconds so closing never hangs when Ollama is slow or gone.</summary>
    public void UnloadBeforeExit()
    {
        if (!options.UnloadOnExit)
        {
            return;
        }

        var watch = Stopwatch.StartNew();
        using var limit = new CancellationTokenSource(ExitUnloadLimit);
        bool unloaded;

        try
        {
            var unload = Task.Run(() => residency.UnloadAsync(limit.Token));
            unloaded = unload.Wait(ExitUnloadLimit + TimeSpan.FromMilliseconds(500)) && unload.Result;
        }
        catch (AggregateException exception)
        {
            logger.LogWarning(exception.InnerException, "Language model unload on exit threw");
            unloaded = false;
        }

        logger.LogInformation("Language model unload on exit {Outcome} in {DurationMs} ms", unloaded ? "succeeded" : "failed", watch.ElapsedMilliseconds);
    }
}
