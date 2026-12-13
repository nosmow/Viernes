namespace Viernes.Core.Abstractions;

/// <summary>
/// Opens web addresses in the user's default browser. Page content is never read back.
/// </summary>
public interface IWebBrowser
{
    /// <param name="address">An absolute http or https address that was already validated.</param>
    /// <exception cref="InvalidOperationException">Windows could not open the browser.</exception>
    void Open(Uri address);
}
