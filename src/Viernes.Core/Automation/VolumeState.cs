namespace Viernes.Core.Automation;

/// <summary>
/// Master volume of the default speaker, as a 0-100 percentage.
/// </summary>
public sealed record VolumeState(int Percent, bool IsMuted);
