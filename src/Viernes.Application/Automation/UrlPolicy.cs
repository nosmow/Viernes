namespace Viernes.Application.Automation;

/// <summary>
/// Accepts only plain web addresses: http or https, a host name, no embedded credentials, no spaces.
/// "youtube.com" becomes "https://youtube.com"; "javascript:", "file:" and other schemes are rejected.
/// </summary>
public static class UrlPolicy
{
    public const int MaxLength = 2048;
    private const string SchemeSeparator = "://";

    public static Uri? TryNormalize(string address)
    {
        ArgumentNullException.ThrowIfNull(address);
        var text = address.Trim();

        if (text.Length is 0 or > MaxLength || text.Any(character => char.IsWhiteSpace(character) || char.IsControl(character)))
        {
            return null;
        }

        if (!text.Contains(SchemeSeparator, StringComparison.Ordinal))
        {
            // A colon before any slash means another scheme (javascript:, mailto:, ms-settings:); a port needs a dot first.
            var firstColon = text.IndexOf(':', StringComparison.Ordinal);
            var firstDot = text.IndexOf('.', StringComparison.Ordinal);

            if (firstColon >= 0 && (firstDot < 0 || firstColon < firstDot))
            {
                return null;
            }

            text = Uri.UriSchemeHttps + SchemeSeparator + text;
        }

        return Uri.TryCreate(text, UriKind.Absolute, out var uri) && IsAllowed(uri) ? uri : null;
    }

    private static bool IsAllowed(Uri uri) =>
        (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp)
        && uri.UserInfo.Length == 0
        && (uri.Host.Contains('.', StringComparison.Ordinal) || uri.IsLoopback);
}
