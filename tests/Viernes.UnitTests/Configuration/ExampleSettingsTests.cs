using System.Text.Json;
using System.Text.RegularExpressions;

namespace Viernes.UnitTests.Configuration;

/// <summary>
/// Ensures the published example configuration stays valid and free of machine-specific data.
/// </summary>
public sealed partial class ExampleSettingsTests
{
    private static readonly string ExampleSettingsPath =
        Path.Combine(AppContext.BaseDirectory, "TestData", "appsettings.example.json");

    [Fact]
    public void ExampleSettings_IsValidJson()
    {
        using var document = JsonDocument.Parse(File.ReadAllText(ExampleSettingsPath));

        Assert.Equal(JsonValueKind.Object, document.RootElement.ValueKind);
    }

    [Fact]
    public void ExampleSettings_ContainsNoAbsoluteWindowsPaths() =>
        Assert.DoesNotMatch(AbsoluteWindowsPathPattern(), File.ReadAllText(ExampleSettingsPath));

    [Fact]
    public void ExampleSettings_UsesLoopbackOllamaEndpoint()
    {
        using var document = JsonDocument.Parse(File.ReadAllText(ExampleSettingsPath));
        var baseUrl = new Uri(document.RootElement.GetProperty("Ollama").GetProperty("BaseUrl").GetString()!);

        Assert.True(baseUrl.IsLoopback);
    }

    [GeneratedRegex(@"[A-Za-z]:\\\\")]
    private static partial Regex AbsoluteWindowsPathPattern();
}
