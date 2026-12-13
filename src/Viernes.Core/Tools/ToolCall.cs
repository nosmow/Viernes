using System.Text.Json;

namespace Viernes.Core.Tools;

/// <summary>
/// A tool invocation requested by the language model. It is only a request: C# code validates it before running anything.
/// </summary>
public sealed record ToolCall(string Name, JsonElement Arguments);
