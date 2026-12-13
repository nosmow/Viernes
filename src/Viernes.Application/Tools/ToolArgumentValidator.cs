using System.Text.Json;
using Viernes.Core.Tools;

namespace Viernes.Application.Tools;

/// <summary>
/// Checks requested arguments against the tool's schema: an object with only known properties, all required ones present,
/// the right types, integer ranges and string lengths. Anything else from the model is rejected.
/// </summary>
public static class ToolArgumentValidator
{
    /// <summary>Returns null when valid, otherwise the problem found.</summary>
    public static ToolArgumentProblem? Validate(ToolDefinition definition, JsonElement arguments)
    {
        ArgumentNullException.ThrowIfNull(definition);

        if (arguments.ValueKind != JsonValueKind.Object)
        {
            return Invalid("Arguments are not a JSON object.");
        }

        var schema = definition.ParametersSchema;
        var properties = schema.GetProperty("properties");

        foreach (var argument in arguments.EnumerateObject())
        {
            if (!properties.TryGetProperty(argument.Name, out var property))
            {
                // The name is chosen by the model and is not logged.
                return Invalid("Unknown argument.");
            }

            if (CheckValue(argument.Name, property, argument.Value) is { } error)
            {
                return error;
            }
        }

        foreach (var required in schema.GetProperty("required").EnumerateArray())
        {
            var name = required.GetString()!;

            if (!arguments.TryGetProperty(name, out _))
            {
                return Invalid($"Missing argument '{name}'.");
            }
        }

        return null;
    }

    private static ToolArgumentProblem? CheckValue(string name, JsonElement property, JsonElement value) =>
        property.GetProperty("type").GetString() switch
        {
            ToolSchema.StringType => CheckString(name, property, value),
            ToolSchema.IntegerType => CheckInteger(name, property, value),
            ToolSchema.BooleanType => value.ValueKind is JsonValueKind.True or JsonValueKind.False ? null : Invalid($"'{name}' must be a boolean."),
            var type => Invalid($"'{name}' has an unsupported schema type '{type}'."),
        };

    private static ToolArgumentProblem? CheckString(string name, JsonElement property, JsonElement value)
    {
        if (value.ValueKind != JsonValueKind.String)
        {
            return Invalid($"'{name}' must be a string.");
        }

        var text = value.GetString()!;

        if (string.IsNullOrWhiteSpace(text))
        {
            return Invalid($"'{name}' is empty.");
        }

        if (property.TryGetProperty("maxLength", out var maxLength) && text.Length > maxLength.GetInt32())
        {
            return Invalid($"'{name}' is longer than {maxLength.GetInt32()} characters.");
        }

        return text.Any(char.IsControl) ? Invalid($"'{name}' contains control characters.") : null;
    }

    private static ToolArgumentProblem? CheckInteger(string name, JsonElement property, JsonElement value)
    {
        // Models sometimes write 30.0 for 30; a whole number is accepted, a fraction is not.
        if (value.ValueKind != JsonValueKind.Number || !value.TryGetDouble(out var number) || number != Math.Floor(number))
        {
            return Invalid($"'{name}' must be an integer.");
        }

        var minimum = property.TryGetProperty("minimum", out var low) ? low.GetInt32() : int.MinValue;
        var maximum = property.TryGetProperty("maximum", out var high) ? high.GetInt32() : int.MaxValue;

        return number < minimum || number > maximum
            ? new ToolArgumentProblem($"'{name}' = {number} is outside {minimum}..{maximum}.", ToolMessages.OutOfRange(minimum, maximum))
            : null;
    }

    private static ToolArgumentProblem Invalid(string detail) => new(detail, ToolMessages.InvalidArguments);
}
