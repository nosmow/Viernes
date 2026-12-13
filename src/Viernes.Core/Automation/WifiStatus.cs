namespace Viernes.Core.Automation;

/// <summary>
/// State of the Wi-Fi adapter and its connection.
/// </summary>
/// <param name="HasAdapter">False when the computer has no Wi-Fi radio.</param>
/// <param name="IsOn">Whether the radio is switched on.</param>
/// <param name="NetworkName">Connected network, or null when not connected or Windows hides it.</param>
/// <param name="HasInternet">Whether Windows reports Internet access.</param>
/// <param name="SignalBars">Signal strength from 0 to 5, or null when not connected.</param>
public sealed record WifiStatus(bool HasAdapter, bool IsOn, string? NetworkName, bool HasInternet, int? SignalBars);
