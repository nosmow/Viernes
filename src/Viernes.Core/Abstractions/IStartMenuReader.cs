using Viernes.Core.Automation;

namespace Viernes.Core.Abstractions;

/// <summary>
/// Lists the applications installed for the current user, as the Start menu shows them.
/// </summary>
public interface IStartMenuReader
{
    /// <summary>Returns no entries when Windows cannot list them.</summary>
    IReadOnlyList<StartMenuEntry> ReadEntries();
}
