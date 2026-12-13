namespace Viernes.Application.Diagnostics;

/// <summary>
/// The requirement a check refers to; the user interface turns it into a localized label.
/// </summary>
public enum RequirementKind
{
    OperatingSystem,
    Processor,
    Memory,
    LanguageModel,
    Microphone,
    SpeechRecognition,
    SpeechSynthesis,
}
