using System.Globalization;
using Viernes.Core.Automation;

namespace Viernes.Application.Tools;

/// <summary>
/// Spanish texts of tool results. They are shown, spoken, or given to the model to word its answer.
/// </summary>
public static class ToolMessages
{
    public static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("es-ES");

    public const string InvalidArguments = "No pude hacerlo porque la petición traía datos no válidos.";
    public const string UnknownTool = "No tengo permitida esa acción.";
    public const string Declined = "De acuerdo, no lo hago.";
    public const string TimedOut = "La acción tardó demasiado y la detuve.";
    public const string ActionFailed = "No pude completar la acción; Windows devolvió un error.";
    public const string NoSpeaker = "No encuentro un altavoz con control de volumen.";
    public const string Muted = "Silencié el sonido.";
    public const string Unmuted = "Reactivé el sonido.";
    public const string WifiNoAdapter = "Este equipo no tiene Wi-Fi.";
    public const string WifiAccessDenied =
        "Windows no me permite controlar el Wi-Fi. Abrí la configuración de Wi-Fi para que lo cambies tú.";
    public const string WifiUnavailable = "El Wi-Fi está bloqueado por el sistema, por ejemplo por el modo avión o un interruptor.";
    public const string WifiOffQuestion = "Si apago el Wi-Fi perderás la conexión a Internet. ¿Lo apago?";
    public const string NothingToType = "No me dijiste qué escribir.";
    public const string NoMediaPlaying = "No hay nada sonando que pueda controlar.";
    public const string MediaRefused = "La aplicación que está sonando no aceptó la orden.";
    public const string UrlRejected = "Solo puedo abrir direcciones web normales que empiecen por http o https.";

    public static string TooManyActions(int maximum) => $"No hago más de {maximum} acciones a la vez; pídeme el resto después.";

    public static string OutOfRange(int minimum, int maximum) => $"El valor debe estar entre {minimum} y {maximum}.";

    public static string AppNotAllowed(string name) =>
        $"No encontré «{name}» entre tus aplicaciones. Si está instalada, dime su nombre como aparece en el menú Inicio.";

    public static string AppOpened(string name) => $"Abrí {name}.";

    public static string AppCannotClose(string name) => $"No tengo permitido cerrar {name}.";

    public static string AppNotRunning(string name) => $"{name} no está abierto.";

    public static string CloseQuestion(string name) => $"¿Cierro {name}? Si tiene cambios sin guardar, te preguntará antes.";

    public static string AppClosed(string name) => $"Cerré {name}.";

    public static string AppStillOpen(string name) =>
        $"Pedí a {name} que se cerrara, pero sigue abierto. Puede que esté preguntando si guardas los cambios.";

    public static string AppNoWindow(string name) => $"{name} no tiene una ventana que pueda cerrar de forma segura.";

    public static string SearchOpened(string query) => $"Abrí Google con la búsqueda «{query}».";

    public static string YouTubeVideoOpened(string query) => $"Puse «{query}» en YouTube.";

    public static string YouTubeSearchOpened(string query) => $"No pude elegir un video, así que abrí YouTube con la búsqueda «{query}».";

    public static string SpotifyPlaying(string query) => $"Puse «{query}» en Spotify.";

    public static string SpotifySearchOpened(string query) =>
        $"Abrí Spotify buscando «{query}», pero no pude darle a reproducir; elige el resultado.";

    public static string SpotifyWebOpened(string query) =>
        $"No encontré Spotify instalado, así que abrí Spotify web buscando «{query}».";

    public static string CannotTypeIn(string name) => $"No tengo permitido escribir en {name}.";

    public static string TextTyped(string name) => $"Escribí el texto en {name}.";

    public static string TypingInterrupted(string name) => $"Dejé de escribir en {name} porque cambiaste de ventana.";

    public static string TypingNotFocused(string name) => $"Windows no me dejó traer {name} al frente, así que no escribí nada.";

    public static string CannotPressIn(string name) => $"No tengo permitido pulsar teclas en {name}.";

    public static string UnknownShortcut(string keys) =>
        $"No sé pulsar «{keys}». Uso atajos con Ctrl, Mayús o Alt y una tecla, como Ctrl+S.";

    public static string PressQuestion(string keys, string name) => $"¿Pulso {keys} en {name}?";

    public static string KeysPressed(string keys, string name) => $"Pulsé {keys} en {name}.";

    public static string PressNotFocused(string name) => $"Windows no me dejó traer {name} al frente, así que no pulsé nada.";

    public static string MediaDone(MediaCommand command) => command switch
    {
        MediaCommand.Play => "Reanudé la reproducción.",
        MediaCommand.Pause => "Pausé la reproducción.",
        MediaCommand.Next => "Pasé a la siguiente.",
        _ => "Volví a la anterior.",
    };

    public static string UrlOpened(string host) => $"Abrí {host} en el navegador.";

    public static string VolumeSet(int percent) => $"Volumen al {percent} %.";

    public static string VolumeRaised(int percent) => $"Subí el volumen al {percent} %.";

    public static string VolumeLowered(int percent) => $"Bajé el volumen al {percent} %.";

    public static string VolumeIs(int percent, bool muted) =>
        muted ? $"El volumen está al {percent} %, pero el sonido está silenciado." : $"El volumen está al {percent} %.";

    public static string WifiAlready(bool enabled) => enabled ? "El Wi-Fi ya está activado." : "El Wi-Fi ya está desactivado.";

    public static string WifiChanged(bool enabled) => enabled ? "Activé el Wi-Fi." : "Desactivé el Wi-Fi.";
}
