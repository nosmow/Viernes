using System.Text.Json;

namespace Viernes.Core.Routines;

/// <summary>
/// A sequence of tool calls the user taught by voice and can repeat by name. Each step is checked again when it runs.
/// </summary>
public sealed record Routine(string Name, IReadOnlyList<RoutineStep> Steps);

/// <summary>One recorded tool call: the tool name and the arguments it was called with.</summary>
public sealed record RoutineStep(string ToolName, JsonElement Arguments);
