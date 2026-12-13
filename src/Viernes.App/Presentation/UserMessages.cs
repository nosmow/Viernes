using Viernes.Application.Diagnostics;
using Viernes.Core.Assistant;
using Viernes.Core.LanguageModel;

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
    public const string UnexpectedError = "Ocurrió un error inesperado. Los detalles están en el registro: {0}";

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

    public static string ConfigurationProblems(IReadOnlyList<string> problems) =>
        $"La configuración no es válida y se usan valores por defecto. Corrige settings.json o guarda desde Ajustes. " +
        $"Detalle: {string.Join(" | ", problems)}";

    public static string RequirementLabel(RequirementKind kind) => kind switch
    {
        RequirementKind.OperatingSystem => "Sistema operativo",
        RequirementKind.Processor => "Procesador (hilos)",
        RequirementKind.Memory => "Memoria RAM",
        RequirementKind.LanguageModel => "Modelo de IA",
        _ => kind.ToString(),
    };

    public static string RequirementDetail(RequirementCheck check) => check.Kind switch
    {
        RequirementKind.Memory => $"{check.Value} GB",
        RequirementKind.Processor => $"{check.Value} hilos",
        _ => check.Value,
    };

    public static string StatusLabel(CheckStatus status) => status switch
    {
        CheckStatus.Passed => "Correcto",
        CheckStatus.Warning => "Por debajo de lo recomendado",
        CheckStatus.Failed => "No cumple",
        _ => status.ToString(),
    };
}
