using Viernes.Application.Tools;
using Viernes.Core.Abstractions;
using Viernes.Core.Tools;

namespace Viernes.Application.Automation;

/// <summary>
/// search_web: opens a Google search in the default browser. Results are never read back, so web pages
/// cannot inject instructions and the assistant never claims to know what was found.
/// </summary>
public sealed class SearchWebTool : IAssistantTool
{
    public const string SearchAddress = "https://www.google.com/search?q=";
    private const string QueryParameter = "query";
    private const int MaxQueryLength = 200;
    private readonly IWebBrowser browser;

    public SearchWebTool(IWebBrowser browser)
    {
        this.browser = browser ?? throw new ArgumentNullException(nameof(browser));
    }

    public ToolDefinition Definition { get; } = ToolSchema.Define(
        "search_web",
        "Opens the default browser with a Google search. It does not read the results. For YouTube, songs or videos use search_youtube.",
        ToolParameter.Text(QueryParameter, "Words to search for.", MaxQueryLength));

    public ToolReplyMode ReplyMode => ToolReplyMode.Direct;

    public static Uri BuildSearchUri(string query) => new(SearchAddress + Uri.EscapeDataString(query.Trim()));

    public Task<PreparedToolAction> PrepareAsync(ToolArguments arguments, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(arguments);
        var query = arguments.GetString(QueryParameter).Trim();

        return Task.FromResult(new PreparedToolAction(_ =>
        {
            browser.Open(BuildSearchUri(query));
            return Task.FromResult(ToolResult.Success(ToolMessages.SearchOpened(query)));
        }));
    }
}
