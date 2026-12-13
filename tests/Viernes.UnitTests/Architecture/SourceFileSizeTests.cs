namespace Viernes.UnitTests.Architecture;

/// <summary>
/// Enforces the project rule that no source file exceeds 200 lines.
/// </summary>
public sealed class SourceFileSizeTests
{
    private const int MaxLines = 200;
    private static readonly string[] SourceExtensions = ["*.cs", "*.xaml"];
    private static readonly string[] IgnoredFolders = ["bin", "obj"];

    [Fact]
    public void SourceFiles_HaveAtMost200Lines()
    {
        var root = SolutionLocator.FindRoot().FullName;
        var tooLong = new[] { "src", "tests" }
            .SelectMany(folder => SourceExtensions.SelectMany(pattern =>
                Directory.EnumerateFiles(Path.Combine(root, folder), pattern, SearchOption.AllDirectories)))
            .Where(file => !IsGenerated(root, file))
            .Select(file => (File: Path.GetRelativePath(root, file), Lines: File.ReadLines(file).Count()))
            .Where(entry => entry.Lines > MaxLines)
            .Select(entry => $"{entry.File} ({entry.Lines})")
            .ToArray();

        Assert.Empty(tooLong);
    }

    private static bool IsGenerated(string root, string file) =>
        Path.GetRelativePath(root, file)
            .Split(Path.DirectorySeparatorChar)
            .Any(segment => IgnoredFolders.Contains(segment, StringComparer.OrdinalIgnoreCase));
}
