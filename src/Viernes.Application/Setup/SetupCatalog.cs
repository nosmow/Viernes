using Viernes.Core.Setup;

namespace Viernes.Application.Setup;

/// <summary>
/// The voice assets VIERNES downloads on first use. Addresses are pinned to a commit or release and every file
/// is checked against its SHA-256, so a changed or tampered file is rejected. Inventory: docs/DEPENDENCIES.md.
/// </summary>
public static class SetupCatalog
{
    private const string WhisperCommit = "5359861c739e955e79d9a303bcbc70fb988958b1";
    private const string VadCommit = "9ffd54a1e1ee413ddf265af9913beaf518d1639b";
    private const string VoicesCommit = "787e2bde51f316fdd6727dbe37b765f37c766413";
    private const string VoicePath = "es/es_MX/claude/high/es_MX-claude-high";

    public static SetupAsset WhisperSmall { get; } = new(
        "whisper-small",
        "Reconocimiento de voz (Whisper small)",
        new Uri($"https://huggingface.co/ggerganov/whisper.cpp/resolve/{WhisperCommit}/ggml-small.bin"),
        "1be3a9b2063867b937e64e2ec7483364a79917e157fa98c5d94b5c1fffea987b",
        487_601_967,
        "MIT (pesos de OpenAI Whisper)",
        SetupFolder.WhisperModels,
        "ggml-small.bin");

    public static SetupAsset SileroVad { get; } = new(
        "silero-vad",
        "Detector de voz (Silero VAD)",
        new Uri($"https://huggingface.co/ggml-org/whisper-vad/resolve/{VadCommit}/ggml-silero-v6.2.0.bin"),
        "2aa269b785eeb53a82983a20501ddf7c1d9c48e33ab63a41391ac6c9f7fb6987",
        885_098,
        "MIT (Silero VAD)",
        SetupFolder.WhisperModels,
        "ggml-silero-v6.2.0.bin");

    public static SetupAsset Piper { get; } = new(
        "piper",
        "Síntesis de voz (Piper 2023.11.14-2)",
        new Uri("https://github.com/rhasspy/piper/releases/download/2023.11.14-2/piper_windows_amd64.zip"),
        "f3c58906402b24f3a96d92145f58acba6d86c9b5db896d207f78dc80811efcea",
        22_477_236,
        "MIT (Piper); incluye espeak-ng (GPL-3.0) como programa aparte",
        SetupFolder.Piper,
        "piper.exe",
        IsArchive: true);

    public static SetupAsset VoiceModel { get; } = new(
        "voice-es-mx-claude-high",
        "Voz en español de México (es_MX-claude-high)",
        new Uri($"https://huggingface.co/rhasspy/piper-voices/resolve/{VoicesCommit}/{VoicePath}.onnx"),
        "3ef40a71ea63852cd8ab7e6fa7d2ecdcfa67a0b47c9c48e3f10e02ee02083ea0",
        63_122_309,
        "MIT (repositorio); datos de entrenamiento Apache-2.0",
        SetupFolder.Voices,
        "es_MX-claude-high.onnx");

    public static SetupAsset VoiceConfig { get; } = new(
        "voice-es-mx-claude-high-config",
        "Configuración de la voz",
        new Uri($"https://huggingface.co/rhasspy/piper-voices/resolve/{VoicesCommit}/{VoicePath}.onnx.json"),
        "1afc81f703c0e4cb3b4d7c0dca096b8b54a98806807f0170cf5eb5557723c12d",
        4_963,
        "MIT",
        SetupFolder.Voices,
        "es_MX-claude-high.onnx.json");

    /// <summary>Everything the voice features need, in install order.</summary>
    public static IReadOnlyList<SetupAsset> Voice { get; } = [WhisperSmall, SileroVad, Piper, VoiceModel, VoiceConfig];
}
