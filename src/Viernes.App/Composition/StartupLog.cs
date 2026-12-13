using System.Reflection;
using System.Runtime.InteropServices;
using Microsoft.Extensions.Logging;
using Viernes.App.Configuration;

namespace Viernes.App.Composition;

/// <summary>
/// First log entry of a session: version, system and the configured models, so a shared log explains its context.
/// No user names, paths or conversation text are written.
/// </summary>
internal static class StartupLog
{
    public static void Write(ILogger logger, LoadedSettings settings)
    {
        var version = Assembly.GetExecutingAssembly().GetName().Version?.ToString() ?? "unknown";
        logger.LogInformation(
            "VIERNES {Version} started on {OperatingSystem} ({Architecture}), {LogicalCores} logical cores, .NET {Runtime}; " +
            "model {Model} (keep alive {KeepAlive}), Whisper {WhisperModel} (GPU {WhisperGpu}), voice {Voice}; {ProblemCount} configuration problems",
            version,
            RuntimeInformation.OSDescription,
            RuntimeInformation.OSArchitecture,
            Environment.ProcessorCount,
            Environment.Version,
            settings.Ollama.Model,
            settings.Ollama.KeepAlive,
            settings.Whisper.Model,
            settings.Whisper.UseGpu,
            settings.Piper.Voice,
            settings.Problems.Count);
    }
}
