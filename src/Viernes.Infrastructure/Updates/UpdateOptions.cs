namespace Viernes.Infrastructure.Updates;

/// <summary>
/// Where new versions are published. Empty disables updates; VIERNES only contacts it when the user asks.
/// </summary>
public sealed class UpdateOptions
{
    public const string SectionName = "Updates";

    /// <summary>GitHub repository whose releases hold the installer packages, e.g. https://github.com/owner/repo.</summary>
    public Uri? RepositoryUrl { get; set; }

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
