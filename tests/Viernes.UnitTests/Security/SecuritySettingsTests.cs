using Serilog.Events;
using Viernes.App.Configuration;
using Viernes.UnitTests.TestDoubles;

namespace Viernes.UnitTests.Security;

/// <summary>
/// settings.json is edited by hand; values that would widen what VIERNES may do are rejected and replaced by safe defaults.
/// </summary>
public sealed class SecuritySettingsTests : IDisposable
{
    private readonly TemporaryDirectory directory = new();

    [Theory]
    [InlineData("""{ "Piper": { "ExecutablePath": "C:\\Windows\\System32\\cmd.exe" } }""", "Piper")]
    [InlineData("""{ "Piper": { "ExecutablePath": "C:\\tools\\piper.exe.bat" } }""", "Piper")]
    [InlineData("""{ "Automation": { "MaxToolCallsPerRound": 50 } }""", "Automation")]
    [InlineData("""{ "Automation": { "MaxToolRounds": 0 } }""", "Automation")]
    [InlineData("""{ "Conversation": { "MaxUserMessageCharacters": 1000000 } }""", "Conversation")]
    [InlineData("""{ "Logging": { "MinimumLevel": "Verbose" } }""", "Logging")]
    [InlineData("""{ "Ollama": { "BaseUrl": "http://192.168.1.20:11434" } }""", "Ollama")]
    public void WideningValues_AreRejected(string json, string section)
    {
        var settings = LoadJson(json);

        Assert.Contains(settings.Problems, problem => problem.StartsWith(section, StringComparison.Ordinal));
    }

    [Fact]
    public void PiperExecutable_MayLiveAnywhereWhenItIsPiper()
    {
        var settings = LoadJson("""{ "Piper": { "ExecutablePath": "D:\\Apps\\Piper\\piper.exe" } }""");

        Assert.False(settings.HasProblems);
    }

    [Fact]
    public void LogLevel_DefaultsToInformationAndAcceptsDebug()
    {
        Assert.Equal(LogEventLevel.Information, SettingsLoader.Load(directory.File("missing.json")).Logging.Level);
        Assert.Equal(LogEventLevel.Debug, LoadJson("""{ "Logging": { "MinimumLevel": "debug" } }""").Logging.Level);
    }

    public void Dispose() => directory.Dispose();

    private LoadedSettings LoadJson(string json)
    {
        var path = directory.File("settings.json");
        File.WriteAllText(path, json);
        return SettingsLoader.Load(path);
    }
}
