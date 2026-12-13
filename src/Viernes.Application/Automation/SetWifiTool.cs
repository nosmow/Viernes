using Viernes.Application.Tools;
using Viernes.Core.Abstractions;
using Viernes.Core.Automation;
using Viernes.Core.Tools;

namespace Viernes.Application.Automation;

/// <summary>
/// set_wifi: switches the Wi-Fi radio. Turning it off cuts the Internet connection, so it needs confirmation.
/// When Windows does not let apps control radios, the Wi-Fi settings page is opened instead.
/// </summary>
public sealed class SetWifiTool : IAssistantTool
{
    private const string EnabledParameter = "enabled";
    private readonly INetworkStatusService network;

    public SetWifiTool(INetworkStatusService network)
    {
        this.network = network ?? throw new ArgumentNullException(nameof(network));
    }

    public ToolDefinition Definition { get; } = ToolSchema.Define(
        "set_wifi",
        "Turns the Wi-Fi radio on or off. Turning it off requires user confirmation.",
        ToolParameter.Flag(EnabledParameter, "true to turn Wi-Fi on, false to turn it off."));

    public ToolReplyMode ReplyMode => ToolReplyMode.Direct;

    public async Task<PreparedToolAction> PrepareAsync(ToolArguments arguments, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(arguments);
        var enabled = arguments.GetBoolean(EnabledParameter);
        var status = await network.GetWifiStatusAsync(cancellationToken).ConfigureAwait(false);

        if (!status.HasAdapter)
        {
            return PreparedToolAction.Immediate(ToolResult.Failure(ToolMessages.WifiNoAdapter));
        }

        if (status.IsOn == enabled)
        {
            return PreparedToolAction.Immediate(ToolResult.Success(ToolMessages.WifiAlready(enabled)));
        }

        return new PreparedToolAction(token => ChangeAsync(enabled, token))
        {
            ConfirmationQuestion = enabled ? null : ToolMessages.WifiOffQuestion,
        };
    }

    private async Task<ToolResult> ChangeAsync(bool enabled, CancellationToken cancellationToken)
    {
        var outcome = await network.SetWifiEnabledAsync(enabled, cancellationToken).ConfigureAwait(false);

        switch (outcome)
        {
            case WifiChangeOutcome.Changed:
                return ToolResult.Success(ToolMessages.WifiChanged(enabled));
            case WifiChangeOutcome.AccessDenied:
                network.OpenWifiSettings();
                return ToolResult.Failure(ToolMessages.WifiAccessDenied);
            case WifiChangeOutcome.NoAdapter:
                return ToolResult.Failure(ToolMessages.WifiNoAdapter);
            default:
                return ToolResult.Failure(ToolMessages.WifiUnavailable);
        }
    }
}
