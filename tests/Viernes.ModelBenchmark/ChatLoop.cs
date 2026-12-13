using System.Diagnostics;
using Viernes.Application.Conversation;
using Viernes.Core.Abstractions;
using Viernes.Core.LanguageModel;

namespace Viernes.ModelBenchmark;

/// <summary>
/// Interactive text conversation in the console, using the same conversation service the app will use.
/// </summary>
internal static class ChatLoop
{
    private const string ExitCommand = "/salir";
    private const string ResetCommand = "/reiniciar";

    public static async Task RunAsync(ILanguageModelService service, CancellationToken cancellationToken)
    {
        var conversation = new ConversationService(service, new ConversationSettings());
        Console.WriteLine($"VIERNES ({service.ModelName}). Escribe {ExitCommand} para salir o {ResetCommand} para borrar el contexto.");

        while (!cancellationToken.IsCancellationRequested)
        {
            Console.Write("> ");
            var input = Console.ReadLine();

            if (input is null || input.Trim() == ExitCommand)
            {
                return;
            }

            if (input.Trim() == ResetCommand)
            {
                conversation.Reset();
                Console.WriteLine("Contexto borrado.");
                continue;
            }

            if (!string.IsNullOrWhiteSpace(input))
            {
                await SendAsync(conversation, input, cancellationToken);
            }
        }
    }

    private static async Task SendAsync(ConversationService conversation, string input, CancellationToken cancellationToken)
    {
        var stopwatch = Stopwatch.StartNew();

        try
        {
            var reply = await conversation.SendAsync(input, cancellationToken);
            Console.WriteLine($"VIERNES: {reply.Content}");
            Console.WriteLine($"  [{stopwatch.Elapsed.TotalSeconds:0.00} s · {reply.Metrics.TokensPerSecond:0.0} tok/s]");
        }
        catch (LanguageModelException exception)
        {
            Console.WriteLine($"  [error {exception.Failure}: {exception.Message}]");
        }
    }
}
