using Viernes.Application.Diagnostics;
using Viernes.Core.Assistant;
using Viernes.Core.LanguageModel;
using Viernes.Core.Voice;

namespace Viernes.App.Presentation;

/// <summary>
/// Spanish texts shown to the user. Kept in one place so wording stays consistent and easy to review.
/// </summary>
internal static class UserMessages
{
    public const string ReplyCancelled = "Respuesta cancelada.";
    public const string EmptyReply = "(El modelo no devolvió texto.)";
    public const string SettingsSaved = "Ajustes guardados. Modelo activo: {0}.";
    public const string SettingsInvalid = "Ajustes no válidos: {0}";
    public const string SettingsNotSaved = "No se pudieron guardar los ajustes: {0}";
    public const string ModelsListed = "{0} modelos instalados.";
    public const string DataNotFullyDeleted = "Algunos archivos estaban en uso y no se borraron. Puedes eliminarlos a mano en {0}.";
    public const string UnexpectedError = "Ocurrió un error inesperado. Los detalles están en el registro: {0}";
    public const string MicrophoneOn = "Micrófono activado: di «Viernes» y tu pregunta. Pulsa para apagarlo.";
    public const string MicrophoneOff = "Micrófono apagado. Pulsa para que VIERNES escuche la palabra de activación.";
    public const string SpeechFailedNote = "No se pudo leer la respuesta en voz alta.";
    public const string SystemDefaultDevice = "Predeterminado de Windows";
    public const string SystemDefaultDeviceNamed = "Predeterminado ({0})";
    public const string VoiceDevicesSaved = "Dispositivos guardados y aplicados.";
    public const string VoiceSample = "Hola, soy Viernes. Así suena mi voz.";
    private const string DataFolder = @"%LOCALAPPDATA%\Viernes";

    public static string StateLabel(AssistantState state) => state switch
    {
        AssistantState.Idle => "En espera",
        AssistantState.Listening => "Escuchando…",
        AssistantState.Thinking => "Pensando…",
        AssistantState.Responding => "Respondiendo…",
        AssistantState.Error => "Algo salió mal",
        _ => state.ToString(),
    };

    public static string Failure(LanguageModelFailure failure, string modelName) => failure switch
    {
        LanguageModelFailure.ServiceUnavailable => Unavailable(ModelAvailability.ServiceUnavailable, modelName),
        LanguageModelFailure.ModelMissing => Unavailable(ModelAvailability.ModelMissing, modelName),
        LanguageModelFailure.Timeout => "El modelo tardó demasiado en responder. Inténtalo de nuevo o usa un modelo más pequeño.",
        LanguageModelFailure.InvalidResponse => "Ollama devolvió una respuesta que no se pudo leer.",
        LanguageModelFailure.ServerError => "Ollama informó de un error al generar la respuesta. Revisa el registro de Ollama.",
        _ => failure.ToString(),
    };

    public static string Unavailable(ModelAvailability availability, string modelName) => availability switch
    {
        ModelAvailability.ServiceUnavailable =>
            "No puedo conectar con Ollama. Comprueba que esté instalado y en ejecución (ollama.com).",
        ModelAvailability.ModelMissing =>
            $"El modelo «{modelName}» no está instalado. Instálalo con: ollama pull {modelName}",
        _ => string.Empty,
    };

    public static string Voice(VoiceFailure failure) => failure switch
    {
        VoiceFailure.MicrophoneUnavailable =>
            "No encuentro un micrófono disponible. Conéctalo o permite el acceso en Configuración > Privacidad > Micrófono.",
        VoiceFailure.MicrophoneMuted =>
            "El micrófono está silenciado en Windows. Actívalo (icono de sonido > Micrófono) o elige otro micrófono debajo del botón.",
        VoiceFailure.DeviceDisconnected => "Se desconectó el micrófono y dejé de escuchar. Conéctalo y vuelve a activarlo.",
        VoiceFailure.OutputUnavailable => "No hay altavoces ni auriculares disponibles; las respuestas se muestran solo como texto.",
        VoiceFailure.RecognitionModelMissing =>
            $"Falta el modelo de reconocimiento de voz en {DataFolder}\\models\\whisper. Consulta docs/VOICE.md.",
        VoiceFailure.RecognitionFailed => "No pude reconocer lo que dijiste. Inténtalo de nuevo.",
        VoiceFailure.SynthesizerMissing => $"Piper no está instalado en {DataFolder}\\piper; las respuestas se muestran solo como texto.",
        VoiceFailure.VoiceModelMissing => $"Falta la voz de Piper en {DataFolder}\\voices; las respuestas se muestran solo como texto.",
        VoiceFailure.SynthesisFailed => "La voz falló al leer la respuesta; se muestra solo como texto.",
        _ => failure.ToString(),
    };

    public static string ConfigurationProblems(IReadOnlyList<string> problems) =>
        $"La configuración no es válida y se usan valores por defecto. Corrige settings.json o guarda desde Ajustes. " +
        $"Detalle: {string.Join(" | ", problems)}";

    public static string RequirementLabel(RequirementKind kind) => kind switch
    {
        RequirementKind.OperatingSystem => "Sistema operativo",
        RequirementKind.Processor => "Procesador (hilos)",
        RequirementKind.Memory => "Memoria RAM",
        RequirementKind.LanguageModel => "Modelo de IA",
        RequirementKind.Microphone => "Micrófonos",
        RequirementKind.SpeechRecognition => "Reconocimiento de voz",
        RequirementKind.SpeechSynthesis => "Voz de respuesta",
        _ => kind.ToString(),
    };

    public static string RequirementDetail(RequirementCheck check) => check.Kind switch
    {
        RequirementKind.Memory => $"{check.Value} GB",
        RequirementKind.Processor => $"{check.Value} hilos",
        RequirementKind.Microphone => $"{check.Value} conectados",
        RequirementKind.SpeechRecognition or RequirementKind.SpeechSynthesis => VoiceComponentDetail(check.Value),
        _ => check.Value,
    };

    private static string VoiceComponentDetail(string value) =>
        Enum.TryParse<VoiceFailure>(value, out var failure)
            ? failure switch
            {
                VoiceFailure.SynthesizerMissing => "Piper no instalado",
                _ => "Falta el modelo",
            }
            : "Listo";

    public static string StatusLabel(CheckStatus status) => status switch
    {
        CheckStatus.Passed => "Correcto",
        CheckStatus.Warning => "Por debajo de lo recomendado",
        CheckStatus.Failed => "No cumple",
        _ => status.ToString(),
    };
}
