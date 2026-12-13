namespace Viernes.App.Presentation;

/// <summary>
/// One option of "keep the model loaded": the Ollama keep_alive value and its Spanish label.
/// </summary>
public sealed record KeepAliveChoice(string Value, string Label)
{
    public static IReadOnlyList<KeepAliveChoice> Defaults { get; } =
    [
        new("0", "Descargarlo tras cada respuesta (menos memoria, más lento)"),
        new("5m", "5 minutos"),
        new("10m", "10 minutos (recomendado)"),
        new("30m", "30 minutos"),
        new("1h", "1 hora"),
    ];

    /// <summary>The known choices, plus the given value when it was set by hand in settings.json.</summary>
    public static IReadOnlyList<KeepAliveChoice> Including(string value) =>
        Defaults.Any(choice => choice.Value == value) ? Defaults : [.. Defaults, new(value, value)];

    public override string ToString() => Label;
}
