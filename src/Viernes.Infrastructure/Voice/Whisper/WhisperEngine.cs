using Whisper.net;
using Whisper.net.LibraryLoader;

namespace Viernes.Infrastructure.Voice.Whisper;

/// <summary>
/// The loaded native objects: recognition model, its processor and the optional voice activity detector.
/// </summary>
internal sealed class WhisperEngine : IDisposable
{
    private readonly WhisperFactory factory;
    private readonly WhisperVadFactory? vadFactory;
    private readonly WhisperVadProcessor? vad;

    private WhisperEngine(WhisperFactory factory, WhisperProcessor processor, WhisperVadFactory? vadFactory, WhisperVadProcessor? vad, bool useGpu)
    {
        this.factory = factory;
        Processor = processor;
        this.vadFactory = vadFactory;
        this.vad = vad;
        // The loaded native library is process-wide; with the GPU turned off it still runs on the CPU.
        Runtime = useGpu ? RuntimeOptions.LoadedLibrary?.ToString() : "Cpu";
    }

    public WhisperProcessor Processor { get; }

    public string? Runtime { get; }

    public static WhisperEngine Load(WhisperOptions options, string modelPath, string? vadModelPath)
    {
        var factoryOptions = new WhisperFactoryOptions { UseGpu = options.UseGpu };
        var factory = WhisperFactory.FromPath(modelPath, factoryOptions);
        var processor = factory.CreateBuilder()
            .WithLanguage(options.Language)
            .WithThreads(options.EffectiveThreads)
            .WithPrompt(options.Prompt)
            .WithNoContext()
            .Build();

        if (vadModelPath is null)
        {
            return new WhisperEngine(factory, processor, null, null, options.UseGpu);
        }

        // The detector is tiny; the CPU avoids competing with the recognizer and the language model for GPU memory.
        var vadFactory = WhisperVadFactory.FromPath(vadModelPath, new WhisperFactoryOptions { UseGpu = false });
        var vad = vadFactory.CreateBuilder().WithThreads(1).Build();
        return new WhisperEngine(factory, processor, vadFactory, vad, options.UseGpu);
    }

    public bool IsOnCpu => Runtime is null || Runtime.StartsWith("Cpu", StringComparison.Ordinal);

    /// <summary>
    /// GPU backends compile their shaders on the first transcription (up to ~20 s with Vulkan); doing it here keeps that
    /// wait out of the user's first command.
    /// </summary>
    public async Task WarmUpAsync(CancellationToken cancellationToken)
    {
        await foreach (var segment in Processor.ProcessAsync(new float[Viernes.Core.Voice.AudioFormat.CaptureSampleRate], cancellationToken)
            .ConfigureAwait(false))
        {
            _ = segment;
        }
    }

    public bool ContainsSpeech(float[] samples) => vad is null || vad.DetectSpeech(samples).Count > 0;

    public void Dispose()
    {
        vad?.Dispose();
        vadFactory?.Dispose();
        Processor.Dispose();
        factory.Dispose();
    }
}
