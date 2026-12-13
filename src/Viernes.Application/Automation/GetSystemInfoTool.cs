using System.Text;
using Viernes.Application.Tools;
using Viernes.Core.Abstractions;
using Viernes.Core.Automation;
using Viernes.Core.Tools;

namespace Viernes.Application.Automation;

/// <summary>
/// get_system_info: gives the model current processor, memory, disk and battery figures, in Spanish, to answer from.
/// </summary>
public sealed class GetSystemInfoTool : IAssistantTool
{
    private const double BytesPerGigabyte = 1024d * 1024 * 1024;
    private readonly ISystemInformationService systemInformation;

    public GetSystemInfoTool(ISystemInformationService systemInformation)
    {
        this.systemInformation = systemInformation ?? throw new ArgumentNullException(nameof(systemInformation));
    }

    public ToolDefinition Definition { get; } = ToolSchema.Define(
        "get_system_info",
        "Reports CPU, memory, disk and battery usage, uptime and the Windows version.");

    public ToolReplyMode ReplyMode => ToolReplyMode.ModelSummarizes;

    public static string Describe(SystemInformation info)
    {
        ArgumentNullException.ThrowIfNull(info);
        var culture = ToolMessages.Culture;
        var text = new StringBuilder();
        text.Append(culture, $"Procesador: {info.ProcessorName}, {info.LogicalProcessors} hilos, uso actual {info.ProcessorUsagePercent:0} %. ");
        text.Append(culture, $"Memoria: {Gigabytes(info.AvailableMemoryBytes)} GB libres de {Gigabytes(info.TotalMemoryBytes)} GB. ");

        foreach (var drive in info.Drives)
        {
            text.Append(culture, $"Disco {drive.Name}: {Gigabytes(drive.FreeBytes)} GB libres de {Gigabytes(drive.TotalBytes)} GB. ");
        }

        if (info.BatteryPercent is { } battery)
        {
            text.Append(culture, $"Batería: {battery} %{(info.IsCharging == true ? ", cargando" : string.Empty)}. ");
        }
        else
        {
            text.Append("Sin batería (equipo de escritorio o conectado sin batería). ");
        }

        text.Append(culture, $"Encendido desde hace {(int)info.Uptime.TotalHours} h {info.Uptime.Minutes} min. ");
        text.Append(culture, $"Sistema: {info.OperatingSystem}.");
        return text.ToString();
    }

    public Task<PreparedToolAction> PrepareAsync(ToolArguments arguments, CancellationToken cancellationToken) =>
        Task.FromResult(new PreparedToolAction(async token =>
            ToolResult.Success(Describe(await systemInformation.GetAsync(token).ConfigureAwait(false)))));

    private static string Gigabytes(long bytes) => (bytes / BytesPerGigabyte).ToString("0.0", ToolMessages.Culture);
}
