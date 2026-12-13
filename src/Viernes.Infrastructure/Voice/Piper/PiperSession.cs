using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;
using Viernes.Core.Abstractions;
using Viernes.Core.Voice;

namespace Viernes.Infrastructure.Voice.Piper;

/// <summary>
/// One piper.exe process: sentences go in through standard input, raw 16-bit PCM comes out of standard output as soon
/// as each sentence is synthesized. Nothing is written to disk. Disposing kills the process.
/// </summary>
internal sealed class PiperSession : ISynthesisSession
{
    private const int ReadBufferSize = 8_192;

    private readonly Process process;
    private string lastError = string.Empty;
    private int completed;
    private bool disposed;

    private PiperSession(Process process, int sampleRate)
    {
        this.process = process;
        SampleRate = sampleRate;
    }

    public int SampleRate { get; }

    public bool IsAlive => !disposed && !process.HasExited;

    /// <exception cref="VoiceException">piper.exe could not be started.</exception>
    public static PiperSession Start(string executablePath, PiperVoice voice, PiperOptions options, int sampleRate)
    {
        var startInfo = new ProcessStartInfo(executablePath)
        {
            WorkingDirectory = Path.GetDirectoryName(executablePath)!,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardInputEncoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false),
        };

        foreach (var argument in BuildArguments(voice, options))
        {
            startInfo.ArgumentList.Add(argument);
        }

        try
        {
            var process = Process.Start(startInfo) ?? throw new VoiceException(VoiceFailure.SynthesizerMissing, "piper.exe did not start.");
            var session = new PiperSession(process, sampleRate);
            process.ErrorDataReceived += (_, args) => session.lastError = args.Data ?? session.lastError;
            process.BeginErrorReadLine();
            return session;
        }
        catch (Win32Exception exception)
        {
            throw new VoiceException(VoiceFailure.SynthesizerMissing, "piper.exe could not be started.", exception);
        }
    }

    public async Task SpeakAsync(string sentence, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(sentence);
        // Piper reads one utterance per line, so line breaks inside the text must not split it.
        var line = sentence.ReplaceLineEndings(" ").Trim();

        if (line.Length == 0)
        {
            return;
        }

        try
        {
            await process.StandardInput.WriteLineAsync(line.AsMemory(), cancellationToken).ConfigureAwait(false);
            await process.StandardInput.FlushAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (IOException exception)
        {
            throw new VoiceException(VoiceFailure.SynthesisFailed, $"Piper stopped: {lastError}", exception);
        }
    }

    public void Complete()
    {
        if (Interlocked.Exchange(ref completed, 1) == 0 && IsAlive)
        {
            process.StandardInput.Close();
        }
    }

    public async IAsyncEnumerable<ReadOnlyMemory<byte>> ReadAudioAsync([EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var output = process.StandardOutput.BaseStream;
        var buffer = new byte[ReadBufferSize];
        int read;

        while ((read = await ReadChunkAsync(output, buffer, cancellationToken).ConfigureAwait(false)) > 0)
        {
            yield return buffer.AsSpan(0, read).ToArray();
        }

        if (disposed)
        {
            yield break;
        }

        await process.WaitForExitAsync(cancellationToken).ConfigureAwait(false);

        if (process.ExitCode != 0 && !disposed)
        {
            throw new VoiceException(
                VoiceFailure.SynthesisFailed,
                string.Create(CultureInfo.InvariantCulture, $"Piper exited with code {process.ExitCode}: {lastError}"));
        }
    }

    public ValueTask DisposeAsync()
    {
        if (disposed)
        {
            return ValueTask.CompletedTask;
        }

        disposed = true;

        try
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
            }
        }
        catch (InvalidOperationException)
        {
            // The process ended between the check and the kill.
        }

        process.Dispose();
        return ValueTask.CompletedTask;
    }

    // Killing the process on interruption closes the pipe under the reader; that simply ends the audio.
    private async Task<int> ReadChunkAsync(Stream output, byte[] buffer, CancellationToken cancellationToken)
    {
        try
        {
            return await output.ReadAsync(buffer, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception) when (disposed && exception is IOException or ObjectDisposedException)
        {
            return 0;
        }
    }

    private static string[] BuildArguments(PiperVoice voice, PiperOptions options) =>
    [
        "--quiet",
        "--model", voice.ModelPath,
        "--config", voice.ConfigPath,
        "--output_raw",
        "--length_scale", options.LengthScale.ToString(CultureInfo.InvariantCulture),
        "--sentence_silence", options.SentenceSilenceSeconds.ToString(CultureInfo.InvariantCulture),
    ];
}
