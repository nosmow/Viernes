namespace Viernes.Infrastructure.Updates;

/// <summary>
/// Where new versions are published. VIERNES only contacts it when the user presses "Buscar actualizaciones".
/// </summary>
public sealed class UpdateOptions
{
    public const string SectionName = "Updates";

    /// <summary>Official repository of VIERNES; its GitHub releases hold the installer packages.</summary>
    public static readonly Uri OfficialRepository = new("https://github.com/nosmow/Viernes");

    /// <summary>GitHub repository whose releases hold the installer packages (https://github.com/owner/repo).</summary>
    public Uri? RepositoryUrl { get; set; } = OfficialRepository;

    public bool IncludePrereleases { get; set; }

    public IReadOnlyList<string> Validate()
    {
        if (RepositoryUrl is null)
        {
            return [];
        }

        var valid = RepositoryUrl.IsAbsoluteUri
            && RepositoryUrl.Scheme == Uri.UriSchemeHttps
            && string.Equals(RepositoryUrl.Host, "github.com", StringComparison.OrdinalIgnoreCase)
            && string.IsNullOrEmpty(RepositoryUrl.UserInfo)
            && RepositoryUrl.AbsolutePath.Trim('/').Split('/').Length == 2;

        return valid ? [] : ["RepositoryUrl must be https://github.com/<owner>/<repository>."];
    }
}
