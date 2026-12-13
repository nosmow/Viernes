using System.Diagnostics;
using System.Text;
using Viernes.Core.Abstractions;
using Viernes.Core.Voice;
using Whisper.net;

namespace Viernes.Infrastructure.Voice.Whisper;

/// <summary>
/// Local speech recognition with whisper.cpp (Whisper.net). The model is loaded once and reused; calls are serialized
/// because a processor is not thread-safe. Utterances the Silero detector finds silent are skipped without transcribing.
/// </summary>
public sealed class WhisperSpeechRecognizer : ISpeechRecognizer, IDisposable
{
    private readonly WhisperOptions options;
    private readonly string modelPath;
    private readonly string? cpuModelPath;
    private readonly string? vadModelPath;
    private readonly SemaphoreSlim gate = new(1, 1);
    private WhisperEngine? engine;

    public WhisperSpeechRecognizer(WhisperOptions options, string modelsDirectory)
    {
        this.options = options ?? throw new ArgumentNullException(nameof(options));
        ArgumentException.ThrowIfNullOrWhiteSpace(modelsDirectory);
        modelPath = Path.Combine(modelsDirectory, options.Model);
        cpuModelPath = options.HasCpuModel ? Path.Combine(modelsDirectory, options.CpuModel) : null;
        vadModelPath = options.HasVad ? Path.Combine(modelsDirectory, options.VadModel) : null;
    }

    /// <summary>Native backend in use (e.g. Vulkan or Cpu), known once the model is loaded.</summary>
    public string? Runtime => engine?.Runtime;

    public VoiceFailure? CheckAvailability() =>
        File.Exists(modelPath) && (vadModelPath is null || File.Exists(vadModelPath)) ? null : VoiceFailure.RecognitionModelMissing;

    public async Task PrepareAsync(CancellationToken cancellationToken)
    {
        await gate.WaitAsync(cancellationToken).ConfigureAwait(false);

        try
        {
            var loaded = await Task.Run(EnsureLoaded, cancellationToken).ConfigureAwait(false);
            await loaded.WarmUpAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (WhisperProcessingException exception)
        {
            throw new VoiceException(VoiceFailure.RecognitionFailed, "The speech model could not be prepared.", exception);
        }
        finally
        {
            gate.Release();
        }
    }

    public async Task ReleaseAsync()
    {
        // Waits for a transcription in progress, which owns the engine until it ends.
        await gate.WaitAsync().ConfigureAwait(false);

        try
        {
            engine?.Dispose();
            engine = null;
        }
        finally
        {
            gate.Release();
        }
    }

    public async Task<Transcription> TranscribeAsync(float[] samples, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(samples);
        await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        var stopwatch = Stopwatch.StartNew();

        try
        {
            var loaded = await Task.Run(EnsureLoaded, cancellationToken).ConfigureAwait(false);

            if (!loaded.ContainsSpeech(samples))
            {
                return new Transcription(string.Empty, stopwatch.Elapsed);
            }

            var text = new StringBuilder();

            await foreach (var segment in loaded.Processor.ProcessAsync(samples, cancellationToken).ConfigureAwait(false))
            {
                text.Append(segment.Text);
            }

            return new Transcription(text.ToString().Trim(), stopwatch.Elapsed);
        }
        catch (WhisperProcessingException exception)
        {
            throw new VoiceException(VoiceFailure.RecognitionFailed, "Speech recognition failed.", exception);
        }
        finally
        {
            gate.Release();
        }
    }

    public void Dispose()
    {
        engine?.Dispose();
        engine = null;
        gate.Dispose();
    }

    private WhisperEngine EnsureLoaded()
    {
        if (engine is not null)
        {
            return engine;
        }

        if (CheckAvailability() is { } failure)
        {
            throw new VoiceException(failure, $"Speech model not found: {Path.GetFileName(modelPath)}.");
        }

        try
        {
            engine = WhisperEngine.Load(options, modelPath, vadModelPath);

            if (engine.IsOnCpu && cpuModelPath is not null && File.Exists(cpuModelPath))
            {
                engine.Dispose();
                engine = WhisperEngine.Load(options, cpuModelPath, vadModelPath);
            }

            return engine;
        }
        catch (WhisperModelLoadException exception)
        {
            throw new VoiceException(VoiceFailure.RecognitionModelMissing, "The speech model could not be loaded.", exception);
        }
    }
}
