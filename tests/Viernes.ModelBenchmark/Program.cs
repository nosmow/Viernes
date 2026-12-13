using Viernes.Core.LanguageModel;
using Viernes.Infrastructure.AI.Ollama;
using Viernes.ModelBenchmark;

BenchmarkArguments? arguments;

try
{
    arguments = BenchmarkArguments.Parse(args);
}
catch (Exception exception) when (exception is ArgumentException or FormatException)
{
    Console.Error.WriteLine(exception.Message);
    arguments = null;
}

if (arguments is null)
{
    Console.Error.WriteLine(BenchmarkArguments.Usage);
    return 1;
}

var options = new OllamaOptions { RequestTimeoutSeconds = 300, GpuLayers = arguments.CpuOnly ? 0 : null };
options.Model = arguments.Model ?? options.Model;

using var httpClient = new HttpClient { Timeout = Timeout.InfiniteTimeSpan };
var service = new OllamaLanguageModelService(httpClient, options);
using var cancellation = new CancellationTokenSource();
Console.CancelKeyPress += (_, eventArgs) =>
{
    eventArgs.Cancel = true;
    cancellation.Cancel();
};

var availability = await service.CheckAvailabilityAsync(cancellation.Token);

if (availability != ModelAvailability.Ready)
{
    Console.Error.WriteLine(availability == ModelAvailability.ModelMissing
        ? $"El modelo '{options.Model}' no está instalado. Ejecuta: ollama pull {options.Model}"
        : "Ollama no responde en " + options.BaseUrl + ". ¿Está instalado y en ejecución?");
    return 2;
}

try
{
    if (arguments.Command == "chat")
    {
        await ChatLoop.RunAsync(service, cancellation.Token);
    }
    else
    {
        var runner = new BenchmarkRunner(service, new OllamaAdminClient(httpClient, options), options, arguments);
        var report = await runner.RunAsync(cancellation.Token);
        var files = await ReportWriter.WriteAsync(report, arguments.OutputDirectory, cancellation.Token);
        Console.WriteLine($"Informe: {string.Join(", ", files)}");
    }

    return 0;
}
catch (OperationCanceledException)
{
    Console.Error.WriteLine("Cancelado.");
    return 130;
}
