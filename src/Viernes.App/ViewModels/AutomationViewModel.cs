using Viernes.Application.Automation;
using Viernes.Application.Tools;

namespace Viernes.App.ViewModels;

/// <summary>
/// Read-only view of what VIERNES may do on this computer: the allowed applications and the enabled actions.
/// Both are edited in settings.json, so a change always goes through a file the user controls.
/// </summary>
public sealed class AutomationViewModel
{
    public AutomationViewModel(ApplicationCatalog catalog, ToolRegistry registry)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentNullException.ThrowIfNull(registry);
        Applications = catalog.Applications
            .Select(application => new AllowedApplicationItem(
                application.Name,
                string.Join(", ", application.Aliases),
                application.CanClose))
            .ToArray();
        EnabledTools = registry.Definitions.Select(definition => definition.Name).ToArray();
    }

    public IReadOnlyList<AllowedApplicationItem> Applications { get; }

    public IReadOnlyList<string> EnabledTools { get; }
}

/// <summary>One allowed application as listed in the Actions tab.</summary>
public sealed record AllowedApplicationItem(string Name, string Aliases, bool CanClose)
{
    public string Permissions => CanClose ? "Abrir y cerrar" : "Solo abrir";
}
