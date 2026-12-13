using System.Text.RegularExpressions;
using Viernes.Core.LanguageModel;

namespace Viernes.Infrastructure.AI.Ollama;

/// <summary>
/// Settings for the local Ollama runtime, bound from the "Ollama" configuration section.
/// </summary>
public sealed partial class OllamaOptions
{
    public const string SectionName = "Ollama";

    private const int MaxTimeoutSeconds = 600;
    private const int MinContextLength = 512;
    private const int MaxContextLength = 131_072;
    private const double MaxTemperature = 2.0;
    private static readonly TimeSpan MaxKeepAlive = TimeSpan.FromHours(24);

    public Uri BaseUrl { get; set; } = new("http://127.0.0.1:11434");

    public string Model { get; set; } = "qwen3:4b-instruct";

    public int RequestTimeoutSeconds { get; set; } = 60;

    /// <summary>How long Ollama keeps the model loaded after a request, e.g. "10m". "0" unloads it immediately.</summary>
    public string KeepAlive { get; set; } = "10m";

    /// <summary>Frees the model's memory when VIERNES closes instead of waiting for <see cref="KeepAlive"/> to expire.</summary>
    public bool UnloadOnExit { get; set; } = true;

    /// <summary>Starts Ollama when VIERNES opens if it is installed but not running.</summary>
    public bool StartAutomatically { get; set; } = true;

    /// <summary>Loads the model when the microphone is switched on, so the first spoken command answers sooner.</summary>
    public bool PreloadWithMicrophone { get; set; }

    public int ContextLength { get; set; } = 4096;

    public double Temperature { get; set; } = 0.3;

    /// <summary>Thinking mode for models that support it. Null leaves the model default; false lowers latency.</summary>
    public bool? Think { get; set; } = false;

    /// <summary>Layers offloaded to the GPU (Ollama "num_gpu"). Null lets Ollama decide; 0 forces CPU only.</summary>
    public int? GpuLayers { get; set; }

    /// <summary>Returns a copy with the user's model preferences applied; this instance is not changed.</summary>
    public OllamaOptions With(ModelPreferences preferences)
    {
        ArgumentNullException.ThrowIfNull(preferences);
        var copy = (OllamaOptions)MemberwiseClone();
        copy.Model = preferences.Model.Trim();
        copy.Temperature = preferences.Temperature;
        copy.KeepAlive = preferences.KeepAlive.Trim();
        return copy;
    }

    public IReadOnlyList<string> Validate()
    {
        var errors = new List<string>();

        if (!BaseUrl.IsAbsoluteUri || !BaseUrl.IsLoopback || (BaseUrl.Scheme != Uri.UriSchemeHttp && BaseUrl.Scheme != Uri.UriSchemeHttps))
        {
            errors.Add("BaseUrl must be an http(s) loopback address so no data leaves this computer.");
        }

        if (string.IsNullOrWhiteSpace(Model))
        {
            errors.Add("Model is required.");
        }

        if (RequestTimeoutSeconds is <= 0 or > MaxTimeoutSeconds)
        {
            errors.Add($"RequestTimeoutSeconds must be between 1 and {MaxTimeoutSeconds}.");
        }

        if (ContextLength is < MinContextLength or > MaxContextLength)
        {
            errors.Add($"ContextLength must be between {MinContextLength} and {MaxContextLength}.");
        }

        if (Temperature is < 0 or > MaxTemperature)
        {
            errors.Add($"Temperature must be between 0 and {MaxTemperature}.");
        }

        if (!IsValidKeepAlive(KeepAlive))
        {
            errors.Add("KeepAlive must be 0 or a duration up to 24h such as 30s, 10m or 1h.");
        }

        if (GpuLayers is < 0)
        {
            errors.Add("GpuLayers cannot be negative.");
        }

        return errors;
    }

    private static bool IsValidKeepAlive(string? value)
    {
        if (value is "0")
        {
            return true;
        }

        if (value is null || KeepAlivePattern().Match(value) is not { Success: true } match)
        {
            return false;
        }

        var amount = int.Parse(match.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
        var duration = match.Groups[2].Value switch
        {
            "s" => TimeSpan.FromSeconds(amount),
            "m" => TimeSpan.FromMinutes(amount),
            _ => TimeSpan.FromHours(amount),
        };
        return duration <= MaxKeepAlive;
    }

    [GeneratedRegex("^([1-9][0-9]{0,4})(s|m|h)$", RegexOptions.CultureInvariant)]
    private static partial Regex KeepAlivePattern();

    public void EnsureValid()
    {
        var errors = Validate();

        if (errors.Count > 0)
        {
            throw new InvalidOperationException($"Invalid Ollama settings: {string.Join(" ", errors)}");
        }
    }
}
