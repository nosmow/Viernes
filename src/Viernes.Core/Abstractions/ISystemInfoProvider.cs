using Viernes.Core.Diagnostics;

namespace Viernes.Core.Abstractions;

/// <summary>
/// Reads hardware and operating system information of the current computer.
/// </summary>
public interface ISystemInfoProvider
{
    SystemSnapshot GetSnapshot();
}
