using System.Text.Json;
using System.Text.Json.Nodes;
using Viernes.Core.Tools;

namespace Viernes.Application.Tools;

/// <summary>
/// Builds tool definitions with a small JSON Schema (object of string, integer and boolean properties).
/// </summary>
public static class ToolSchema
{
    public const string ObjectType = "object";
    public const string StringType = "string";
    public const string IntegerType = "integer";
    public const string BooleanType = "boolean";

    public static ToolDefinition Define(string name, string description, params ToolParameter[] parameters)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(description);
        var properties = new JsonObject();
        var required = new JsonArray();

        foreach (var parameter in parameters)
        {
            properties[parameter.Name] = ToProperty(parameter);

            if (parameter.IsRequired)
            {
                required.Add(parameter.Name);
            }
        }

        var schema = new JsonObject
        {
            ["type"] = ObjectType,
            ["properties"] = properties,
            ["required"] = required,
        };
        return new ToolDefinition(name, description, JsonSerializer.SerializeToElement(schema));
    }

    public static string TypeName(ToolParameterType type) => type switch
    {
        ToolParameterType.String => StringType,
        ToolParameterType.Integer => IntegerType,
        ToolParameterType.Boolean => BooleanType,
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Unknown parameter type."),
    };

    private static JsonObject ToProperty(ToolParameter parameter)
    {
        var property = new JsonObject
        {
            ["type"] = TypeName(parameter.Type),
            ["description"] = parameter.Description,
        };

        if (parameter.Minimum is { } minimum)
        {
            property["minimum"] = minimum;
        }

        if (parameter.Maximum is { } maximum)
        {
            property["maximum"] = maximum;
        }

        if (parameter.MaxLength is { } maxLength)
        {
            property["maxLength"] = maxLength;
        }

        return property;
    }
}
