using System.Text.Json;

namespace Viernes.Core.Tools;

/// <summary>
/// Typed read access to arguments that already passed the schema check.
/// </summary>
public sealed class ToolArguments
{
    private readonly JsonElement arguments;

    public ToolArguments(JsonElement arguments)
    {
        if (arguments.ValueKind != JsonValueKind.Object)
        {
            throw new ArgumentException("Tool arguments must be a JSON object.", nameof(arguments));
        }

        this.arguments = arguments;
    }

    public string GetString(string name) => Get(name).GetString() ?? string.Empty;

    public int GetInt32(string name)
    {
        var value = Get(name).GetDouble();
        return checked((int)value);
    }

    public bool GetBoolean(string name) => Get(name).GetBoolean();

    private JsonElement Get(string name) =>
        arguments.TryGetProperty(name, out var value)
            ? value
            : throw new KeyNotFoundException($"Argument '{name}' is missing.");
}
