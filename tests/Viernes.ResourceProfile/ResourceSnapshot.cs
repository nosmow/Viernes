namespace Viernes.ResourceProfile;

/// <summary>Memory in use at one moment, in megabytes. GPU is the whole card (null without nvidia-smi).</summary>
internal sealed record ResourceSnapshot(double AppPrivateMb, double PiperMb, double OllamaMb, double? GpuUsedMb);

/// <summary>One measured stage of the profile.</summary>
/// <param name="CpuPercent">Average use of the whole processor (all cores) by VIERNES, Piper and Ollama during the stage.</param>
internal sealed record StageResult(string Name, ResourceSnapshot After, double DurationMs, double CpuPercent);
