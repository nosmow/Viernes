namespace Viernes.App.ViewModels;

/// <summary>
/// One downloadable file as shown in the setup window.
/// </summary>
public sealed record SetupAssetItem(string Name, string Size, string License, bool IsInstalled);
