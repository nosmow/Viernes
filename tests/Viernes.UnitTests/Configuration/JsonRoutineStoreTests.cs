using System.Text.Json;
using Viernes.Core.Routines;
using Viernes.Infrastructure.Configuration;
using Viernes.UnitTests.TestDoubles;

namespace Viernes.UnitTests.Configuration;

public sealed class JsonRoutineStoreTests
{
    [Fact]
    public async Task SavedRoutines_AreLoadedBack()
    {
        using var folder = new TemporaryDirectory();
        var store = new JsonRoutineStore(folder.File("routines.json"));
        var arguments = JsonSerializer.SerializeToElement(new { app_name = "bloc de notas" });

        await store.SaveAsync([new Routine("modo trabajo", [new RoutineStep("open_app", arguments)])], TestContext.Current.CancellationToken);
        var loaded = Assert.Single(await store.LoadAsync(TestContext.Current.CancellationToken));

        Assert.Equal("modo trabajo", loaded.Name);
        var step = Assert.Single(loaded.Steps);
        Assert.Equal("open_app", step.ToolName);
        Assert.Equal("bloc de notas", step.Arguments.GetProperty("app_name").GetString());
    }

    [Fact]
    public async Task DamagedFile_IsKeptAsBackupAndReadAsEmpty()
    {
        using var folder = new TemporaryDirectory();
        var file = folder.File("routines.json");
        await File.WriteAllTextAsync(file, "{ no es json", TestContext.Current.CancellationToken);

        var loaded = await new JsonRoutineStore(file).LoadAsync(TestContext.Current.CancellationToken);

        Assert.Empty(loaded);
        Assert.True(File.Exists(file + ".invalid.bak"));
    }
}
