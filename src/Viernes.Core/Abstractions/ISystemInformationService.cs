using Viernes.Core.Automation;

namespace Viernes.Core.Abstractions;

/// <summary>
/// Reads live processor, memory, disk and battery figures without administrator rights.
/// </summary>
public interface ISystemInformationService
{
    Task<SystemInformation> GetAsync(CancellationToken cancellationToken);
}
