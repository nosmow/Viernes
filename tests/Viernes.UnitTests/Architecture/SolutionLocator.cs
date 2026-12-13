namespace Viernes.UnitTests.Architecture;

/// <summary>
/// Locates source files of the solution from the test output directory.
/// </summary>
internal static class SolutionLocator
{
    private const string SolutionFileName = "Viernes.slnx";

    public static DirectoryInfo FindRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, SolutionFileName)))
        {
            directory = directory.Parent;
        }

        return directory
            ?? throw new DirectoryNotFoundException($"Could not find '{SolutionFileName}' above the test output directory.");
    }

    public static string GetProjectFile(string projectName) =>
        Path.Combine(FindRoot().FullName, "src", projectName, $"{projectName}.csproj");
}
