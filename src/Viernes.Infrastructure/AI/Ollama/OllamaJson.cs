using System.Text.Json;
using System.Text.Json.Serialization;

namespace Viernes.Infrastructure.AI.Ollama;

/// <summary>
/// Serializer settings matching the Ollama REST API conventions.
/// </summary>
internal static class OllamaJson
{
    public static JsonSerializerOptions Options { get; } = CreateOptions();

    private static JsonSerializerOptions CreateOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web)
        {
            PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        };
        options.MakeReadOnly(populateMissingResolver: true);
        return options;
    }
}
