using System.Globalization;
using Viernes.Core.Abstractions;
using Viernes.Core.Voice;

namespace Viernes.Application.Diagnostics;

/// <summary>
/// Checks the voice components. They are optional: without them the assistant still works with the keyboard,
/// so missing pieces are reported as warnings, not failures.
/// </summary>
public sealed class VoiceRequirementsChecker
{
    /// <summary><see cref="RequirementCheck.Value"/> of a voice component that is ready.</summary>
    public const string Ready = "Ready";

    private readonly IAudioCapture capture;
    private readonly ISpeechRecognizer recognizer;
    private readonly ISpeechSynthesizer synthesizer;

    public VoiceRequirementsChecker(IAudioCapture capture, ISpeechRecognizer recognizer, ISpeechSynthesizer synthesizer)
    {
        this.capture = capture ?? throw new ArgumentNullException(nameof(capture));
        this.recognizer = recognizer ?? throw new ArgumentNullException(nameof(recognizer));
        this.synthesizer = synthesizer ?? throw new ArgumentNullException(nameof(synthesizer));
    }

    /// <summary>The value of a failed component check is the <see cref="VoiceFailure"/> name.</summary>
    public IReadOnlyList<RequirementCheck> Check() =>
    [
        CheckMicrophones(capture.ListDevices().Count),
        FromAvailability(RequirementKind.SpeechRecognition, recognizer.CheckAvailability()),
        FromAvailability(RequirementKind.SpeechSynthesis, synthesizer.CheckAvailability()),
    ];

    public static RequirementCheck CheckMicrophones(int count) =>
        new(
            RequirementKind.Microphone,
            count > 0 ? CheckStatus.Passed : CheckStatus.Warning,
            count.ToString(CultureInfo.InvariantCulture));

    public static RequirementCheck FromAvailability(RequirementKind kind, VoiceFailure? failure) =>
        new(kind, failure is null ? CheckStatus.Passed : CheckStatus.Warning, failure?.ToString() ?? Ready);
}
