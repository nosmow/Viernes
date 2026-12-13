using Viernes.Application.Tools;
using Viernes.Core.Abstractions;
using Viernes.Core.Automation;
using Viernes.Core.Tools;

namespace Viernes.Application.Automation;

/// <summary>
/// get_wifi_status: reports the Wi-Fi state as facts for the model to answer the user's actual question.
/// </summary>
public sealed class GetWifiStatusTool : IAssistantTool
{
    private readonly INetworkStatusService network;

    public GetWifiStatusTool(INetworkStatusService network)
    {
        this.network = network ?? throw new ArgumentNullException(nameof(network));
    }

    public ToolDefinition Definition { get; } = ToolSchema.Define(
        "get_wifi_status",
        "Reports whether Wi-Fi is on, which network is connected, the signal and Internet access.");

    public ToolReplyMode ReplyMode => ToolReplyMode.ModelSummarizes;

    public static string Describe(WifiStatus status)
    {
        ArgumentNullException.ThrowIfNull(status);

        if (!status.HasAdapter)
        {
            return ToolMessages.WifiNoAdapter;
        }

        if (!status.IsOn)
        {
            return "Wi-Fi: desactivado.";
        }

        var network = status.NetworkName is { } name ? $"conectado a la red «{name}»" : "no conectado a ninguna red conocida";
        var signal = status.SignalBars is { } bars ? $" Señal: {bars} de 5." : string.Empty;
        var internet = status.HasInternet ? "con acceso a Internet" : "sin acceso a Internet";
        return $"Wi-Fi: activado, {network}, {internet}.{signal}";
    }

    public Task<PreparedToolAction> PrepareAsync(ToolArguments arguments, CancellationToken cancellationToken) =>
        Task.FromResult(new PreparedToolAction(async token =>
            ToolResult.Success(Describe(await network.GetWifiStatusAsync(token).ConfigureAwait(false)))));
}
