namespace Viernes.Infrastructure.Setup;

/// <summary>
/// Downloads may only use HTTPS and the official hosts of the catalog, including the CDNs they redirect to.
/// Every redirect is checked, so a compromised or changed redirect cannot send VIERNES elsewhere.
/// </summary>
internal static class DownloadHostPolicy
{
    private static readonly string[] AllowedDomains =
    [
        "huggingface.co",
        "hf.co",
        "github.com",
        "githubusercontent.com",
    ];

    public static bool IsAllowed(Uri address)
    {
        ArgumentNullException.ThrowIfNull(address);

        if (!address.IsAbsoluteUri || address.Scheme != Uri.UriSchemeHttps || !string.IsNullOrEmpty(address.UserInfo))
        {
            return false;
        }

        var host = address.IdnHost;
        return AllowedDomains.Any(domain =>
            string.Equals(host, domain, StringComparison.OrdinalIgnoreCase)
            || host.EndsWith("." + domain, StringComparison.OrdinalIgnoreCase));
    }
}
