using System.ComponentModel;
using System.Diagnostics;
using Viernes.Core.Abstractions;

namespace Viernes.Infrastructure.Windows.Automation;

/// <summary>
/// Opens web addresses with the user's default browser. The scheme is checked again here,
/// so no other caller can use the shell to open files or other protocols.
/// </summary>
public sealed class DefaultWebBrowser : IWebBrowser
{
    public void Open(Uri address)
    {
        ArgumentNullException.ThrowIfNull(address);

        if (!address.IsAbsoluteUri || (address.Scheme != Uri.UriSchemeHttps && address.Scheme != Uri.UriSchemeHttp))
        {
            throw new ArgumentException("Only absolute http or https addresses can be opened.", nameof(address));
        }

        try
        {
            using var process = Process.Start(new ProcessStartInfo(address.AbsoluteUri) { UseShellExecute = true });
        }
        catch (Win32Exception exception)
        {
            throw new InvalidOperationException($"Windows could not open the browser: {exception.Message}", exception);
        }
    }
}
