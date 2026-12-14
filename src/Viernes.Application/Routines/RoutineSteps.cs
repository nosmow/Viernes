using System.Text.Json;
using Viernes.Core.Tools;

namespace Viernes.Application.Routines;

/// <summary>
/// Which tool calls a routine may hold, and how each step is read back to the user before saving.
/// Only actions are kept: queries answer a moment in time, and the routine tools themselves are never nested.
/// </summary>
public static class RoutineSteps
{
    private static readonly HashSet<string> Replayable = new(StringComparer.Ordinal)
    {
        "open_app", "close_app", "search_web", "search_youtube", "play_on_spotify", "type_text", "press_keys",
        "media_control", "open_url", "set_volume", "change_volume", "mute_volume", "set_wifi",
    };

    public static bool IsReplayable(string toolName) => Replayable.Contains(toolName);

    /// <summary>A short Spanish phrase such as "abrir Spotify".</summary>
    public static string Describe(ToolCall call)
    {
        ArgumentNullException.ThrowIfNull(call);
        var arguments = call.Arguments;

        return call.Name switch
        {
            "open_app" => $"abrir {Text(arguments, "app_name")}",
            "close_app" => $"cerrar {Text(arguments, "app_name")}",
            "search_web" => $"buscar «{Text(arguments, "query")}»",
            "search_youtube" => $"buscar «{Text(arguments, "query")}» en YouTube",
            "play_on_spotify" => $"poner «{Text(arguments, "query")}» en Spotify",
            "type_text" => $"escribir en {Text(arguments, "app_name")}",
            "press_keys" => $"pulsar {Text(arguments, "keys")} en {Text(arguments, "app_name")}",
            "media_control" => DescribeMedia(Text(arguments, "action")),
            "open_url" => "abrir una página web",
            "set_volume" => $"poner el volumen al {Text(arguments, "level")} %",
            "change_volume" => "cambiar el volumen",
            "mute_volume" => "silenciar o reactivar el sonido",
            "set_wifi" => "cambiar el Wi-Fi",
            _ => call.Name,
        };
    }

    private static string DescribeMedia(string action) => action.Trim().ToLowerInvariant() switch
    {
        "pause" or "stop" => "pausar la música",
        "next" or "skip" => "pasar de canción",
        "previous" or "back" => "volver a la canción anterior",
        _ => "reanudar la música",
    };

    private static string Text(JsonElement arguments, string name) =>
        arguments.ValueKind == JsonValueKind.Object && arguments.TryGetProperty(name, out var value)
            ? (value.ValueKind == JsonValueKind.String ? value.GetString() ?? string.Empty : value.GetRawText()).Trim()
            : string.Empty;
}
