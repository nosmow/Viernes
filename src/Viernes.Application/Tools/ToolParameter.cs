namespace Viernes.Application.Tools;

/// <summary>
/// One parameter of a tool, used to build its JSON Schema.
/// </summary>
public sealed record ToolParameter(string Name, ToolParameterType Type, string Description)
{
    public bool IsRequired { get; init; } = true;

    public int? Minimum { get; init; }

    public int? Maximum { get; init; }

    public int? MaxLength { get; init; }

    public static ToolParameter Text(string name, string description, int maxLength) =>
        new(name, ToolParameterType.String, description) { MaxLength = maxLength };

    public static ToolParameter Integer(string name, string description, int minimum, int maximum) =>
        new(name, ToolParameterType.Integer, description) { Minimum = minimum, Maximum = maximum };

    public static ToolParameter Flag(string name, string description) => new(name, ToolParameterType.Boolean, description);
}

/// <summary>JSON Schema types supported by tool parameters.</summary>
public enum ToolParameterType
{
    String,
    Integer,
    Boolean,
}
