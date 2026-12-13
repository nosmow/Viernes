namespace Viernes.Core.Setup;

/// <summary>
/// A file VIERNES can download on first use: fixed official address, expected SHA-256 and size, and license.
/// </summary>
/// <param name="Id">Stable identifier, used in logs.</param>
/// <param name="DisplayName">Name shown to the user.</param>
/// <param name="Source">HTTPS address pinned to a release or commit, so its content never changes.</param>
/// <param name="Sha256">Expected SHA-256 of the downloaded file, lowercase hexadecimal.</param>
/// <param name="SizeBytes">Size of the downloaded file.</param>
/// <param name="License">License shown to the user before downloading.</param>
/// <param name="Folder">Data folder that receives the file.</param>
/// <param name="TargetFile">File name inside <paramref name="Folder"/> whose presence means the asset is installed.</param>
/// <param name="IsArchive">True for a zip whose single root folder is extracted into <paramref name="Folder"/>.</param>
public sealed record SetupAsset(
    string Id,
    string DisplayName,
    Uri Source,
    string Sha256,
    long SizeBytes,
    string License,
    SetupFolder Folder,
    string TargetFile,
    bool IsArchive = false);
