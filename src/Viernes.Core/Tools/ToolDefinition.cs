using System.Text.Json;

namespace Viernes.Core.Tools;

/// <summary>
/// Describes an authorized tool the language model may request, with a JSON Schema for its parameters.
/// </summary>
public sealed record ToolDefinition(string Name, string Description, JsonElement ParametersSchema);
