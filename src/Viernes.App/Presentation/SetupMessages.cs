using System.Globalization;
using Viernes.Core.LanguageModel;
using Viernes.Core.Setup;

namespace Viernes.App.Presentation;

/// <summary>
/// Spanish texts of the first-use setup, updates and data removal.
/// </summary>
internal static class SetupMessages
{
    public const string OllamaNotInstalled =
        "Ollama no está instalado. Descárgalo desde su página oficial, instálalo y pulsa «Comprobar de nuevo».";
    public const string OllamaNotRunning =
        "Ollama no responde. VIERNES intentó abrirlo; si sigue sin responder, ábrelo desde el menú Inicio y pulsa «Comprobar de nuevo».";
    public const string ModelReady = "Modelo de lenguaje listo: {0}.";
    public const string ModelMissing = "Falta el modelo «{0}» (unos {1}). Ollama lo descargará de su registro oficial.";
    public const string ModelDownloading = "Descargando el modelo con Ollama…";
    public const string VoiceReady = "La voz está lista.";
    public const string VoiceMissing = "Faltan {0} archivos: {1} en total. Espacio libre: {2}.";
    public const string VoiceNoSpace = "No hay espacio suficiente: se necesitan {0} y quedan {1} libres.";
    public const string VoiceDownloading = "Descargando y verificando…";
    public const string Cancelled = "Descarga cancelada. Puedes reanudarla cuando quieras.";
    public const string NotInstalledBuild = "Las actualizaciones solo están disponibles en la versión instalada con el instalador.";
    public const string NoUpdateSource = "No hay un repositorio de actualizaciones configurado (Updates:RepositoryUrl en settings.json).";
    public const string UpToDate = "Tienes la última versión.";
    public const string UpdateAvailable = "Hay una versión nueva: {0}.";
    public const string UpdateFailed = "No se pudo consultar o descargar la actualización. Revisa tu conexión e inténtalo más tarde.";
    public const string ConfirmUpdate = "VIERNES se cerrará para instalar la versión {0} y se abrirá de nuevo. ¿Continuar?";
    public const string ConfirmWipe =
        "Se borrarán tus ajustes, registros, modelos de voz y Piper de {0}. Los modelos de Ollama no se tocan. " +
        "VIERNES se cerrará. Esta acción no se puede deshacer. ¿Continuar?";

    /// <summary>Approximate download size of the default model; shown only as a hint.</summary>
    public const string DefaultModelSizeHint = "2,5 GB";

    public static string Size(long bytes) => bytes switch
    {
        >= 1L << 30 => string.Format(CultureInfo.CurrentCulture, "{0:0.0} GB", bytes / (double)(1L << 30)),
        >= 1L << 20 => string.Format(CultureInfo.CurrentCulture, "{0:0} MB", bytes / (double)(1L << 20)),
        _ => string.Format(CultureInfo.CurrentCulture, "{0:0} KB", Math.Max(1, bytes / 1024.0)),
    };

    public static string Format(string template, params object[] values) =>
        string.Format(CultureInfo.CurrentCulture, template, values);

    public static string Model(ModelAvailability availability, string modelName) => availability switch
    {
        ModelAvailability.Ready => Format(ModelReady, modelName),
        ModelAvailability.ModelMissing => Format(ModelMissing, modelName, DefaultModelSizeHint),
        _ => OllamaNotRunning,
    };

    public static string Failure(SetupFailure failure) => failure switch
    {
        SetupFailure.Network => "Falló la conexión durante la descarga. Comprueba tu red y vuelve a intentarlo.",
        SetupFailure.HostNotAllowed => "La descarga intentó usar un servidor no autorizado y se bloqueó.",
        SetupFailure.HashMismatch => "El archivo descargado no coincide con su huella SHA-256 y se descartó por seguridad.",
        SetupFailure.NotEnoughSpace => "No hay espacio suficiente en el disco.",
        SetupFailure.InvalidArchive => "El archivo comprimido de Piper está dañado o no es válido.",
        SetupFailure.WriteFailed => "No se pudo guardar el archivo en tu carpeta de datos. Comprueba los permisos.",
        SetupFailure.OllamaUnavailable => OllamaNotRunning,
        SetupFailure.ModelPullFailed => "Ollama no pudo descargar el modelo. Revisa tu conexión o el registro de Ollama.",
        _ => failure.ToString(),
    };
}
