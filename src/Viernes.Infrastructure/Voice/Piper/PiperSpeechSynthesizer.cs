using System.Text.Json;
using Viernes.Core.Abstractions;
using Viernes.Core.Voice;

namespace Viernes.Infrastructure.Voice.Piper;

/// <summary>
/// Text to speech with Piper. One process is kept ready in the background with the voice already loaded,
/// so a reply starts speaking without waiting for the model to load.
/// </summary>
public sealed class PiperSpeechSynthesizer : ISpeechSynthesizer, IDisposable, IAsyncDisposable
{
    private readonly PiperOptions options;
    private readonly string executablePath;
    private readonly PiperVoice voice;
    private readonly Lock standbyLock = new();
    private PiperSession? standby;
    private int? sampleRate;

    public PiperSpeechSynthesizer(PiperOptions options, string piperDirectory, string voicesDirectory)
    {
        this.options = options ?? throw new ArgumentNullException(nameof(options));
        ArgumentException.ThrowIfNullOrWhiteSpace(piperDirectory);
        ArgumentException.ThrowIfNullOrWhiteSpace(voicesDirectory);
        executablePath = options.ExecutablePath ?? Path.Combine(piperDirectory, PiperOptions.ExecutableName);
        voice = PiperVoice.InFolder(voicesDirectory, options.Voice);
    }

    public VoiceFailure? CheckAvailability() =>
        !File.Exists(executablePath) ? VoiceFailure.SynthesizerMissing
        : !voice.Exists ? VoiceFailure.VoiceModelMissing
        : null;

    public ISynthesisSession StartSession()
    {
        if (CheckAvailability() is { } failure)
        {
            throw new VoiceException(failure, $"Piper or the voice '{options.Voice}' is not installed.");
        }

        PiperSession? ready;

        lock (standbyLock)
        {
            ready = standby is { IsAlive: true } ? standby : null;
            standby = null;
        }

        var session = ready ?? StartProcess();
        Prepare();
        return session;
    }

    public void Prepare() => _ = Task.Run(StartStandby);

    private void StartStandby()
    {
        if (CheckAvailability() is not null)
        {
            return;
        }

        lock (standbyLock)
        {
            if (standby is { IsAlive: true })
            {
                return;
            }

            standby = StartProcessOrNull();
        }
    }

    // Disposing a session only kills its process, which completes synchronously.
    public void Dispose() => DisposeAsync().AsTask().GetAwaiter().GetResult();

    public async ValueTask DisposeAsync()
    {
        PiperSession? toDispose;

        lock (standbyLock)
        {
            toDispose = standby;
            standby = null;
        }

        if (toDispose is not null)
        {
            await toDispose.DisposeAsync().ConfigureAwait(false);
        }
    }

    private PiperSession? StartProcessOrNull()
    {
        try
        {
            return StartProcess();
        }
        catch (VoiceException)
        {
            // The next reply will retry and report the problem to the user.
            return null;
        }
    }

    private PiperSession StartProcess() => PiperSession.Start(executablePath, voice, options, GetSampleRate());

    private int GetSampleRate()
    {
        try
        {
            return sampleRate ??= voice.ReadSampleRate();
        }
        catch (Exception exception) when (exception is IOException or JsonException or UnauthorizedAccessException)
        {
            throw new VoiceException(VoiceFailure.VoiceModelMissing, $"The voice configuration '{options.Voice}' is invalid.", exception);
        }
    }
}
