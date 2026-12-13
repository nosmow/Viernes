using Viernes.Core.Abstractions;

namespace Viernes.UnitTests.TestDoubles;

/// <summary>Records opened addresses instead of starting a browser.</summary>
internal sealed class FakeWebBrowser : IWebBrowser
{
    public List<Uri> Opened { get; } = [];

    public void Open(Uri address) => Opened.Add(address);
}
