using Viernes.Application.Tools;
using Viernes.Core.Abstractions;
using Viernes.Core.Tools;

namespace Viernes.Application.Automation;

/// <summary>
/// open_url: opens a web address in the default browser after <see cref="UrlPolicy"/> accepted it.
/// </summary>
public sealed class OpenUrlTool : IAssistantTool
{
    private const string UrlParameter = "url";
    private readonly IWebBrowser browser;

    public OpenUrlTool(IWebBrowser browser)
    {
        this.browser = browser ?? throw new ArgumentNullException(nameof(browser));
    }

    public ToolDefinition Definition { get; } = ToolSchema.Define(
        "open_url",
        "Opens an http or https web address in the default browser.",
        ToolParameter.Text(UrlParameter, "Web address, e.g. https://www.wikipedia.org or youtube.com.", UrlPolicy.MaxLength));

    public ToolReplyMode ReplyMode => ToolReplyMode.Direct;

    public Task<PreparedToolAction> PrepareAsync(ToolArguments arguments, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(arguments);
        var address = UrlPolicy.TryNormalize(arguments.GetString(UrlParameter)) ?? throw new ToolArgumentException(ToolMessages.UrlRejected);

        return Task.FromResult(new PreparedToolAction(_ =>
        {
            browser.Open(address);
            return Task.FromResult(ToolResult.Success(ToolMessages.UrlOpened(address.Host)));
        }));
    }
}
