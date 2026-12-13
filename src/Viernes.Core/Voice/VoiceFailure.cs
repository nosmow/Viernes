namespace Viernes.Core.Voice;

/// <summary>
/// Why a voice component cannot work; each value maps to a clear message for the user.
/// </summary>
public enum VoiceFailure
{
    MicrophoneUnavailable,
    MicrophoneMuted,
    DeviceDisconnected,
    OutputUnavailable,
    RecognitionModelMissing,
    RecognitionFailed,
    SynthesizerMissing,
    VoiceModelMissing,
    SynthesisFailed,
}
