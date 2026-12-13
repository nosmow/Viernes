using Viernes.Application.Automation;
using Viernes.Core.Abstractions;
using Viernes.Core.Tools;

namespace Viernes.Application.Tools;

/// <summary>
/// The tools offered to the model: every registered tool except those disabled in settings.
/// </summary>
public sealed class ToolRegistry
{
    private readonly Dictionary<string, IAssistantTool> tools = new(StringComparer.Ordinal);

    public ToolRegistry(IEnumerable<IAssistantTool> tools, AutomationOptions options)
    {
        ArgumentNullException.ThrowIfNull(tools);
        ArgumentNullException.ThrowIfNull(options);
        var disabled = new HashSet<string>(options.DisabledTools, StringComparer.Ordinal);

        foreach (var tool in tools.Where(tool => !disabled.Contains(tool.Definition.Name)))
        {
            if (!this.tools.TryAdd(tool.Definition.Name, tool))
            {
                throw new ArgumentException($"Tool '{tool.Definition.Name}' is registered twice.", nameof(tools));
            }
        }

        Definitions = this.tools.Values.Select(tool => tool.Definition).ToArray();
    }

    public IReadOnlyList<ToolDefinition> Definitions { get; }

    public IAssistantTool? Find(string name) => tools.GetValueOrDefault(name);
}
