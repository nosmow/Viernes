using System.Xml.Linq;

namespace Viernes.UnitTests.Architecture;

/// <summary>
/// Guards the layered architecture: dependencies must always point inwards.
/// </summary>
public sealed class LayerDependencyTests
{
    private const string Core = "Viernes.Core";
    private const string Application = "Viernes.Application";
    private const string Infrastructure = "Viernes.Infrastructure";
    private const string App = "Viernes.App";

    [Fact]
    public void Core_HasNoProjectReferences() =>
        Assert.Empty(GetProjectReferences(Core));

    [Fact]
    public void Core_HasNoPackageReferences() =>
        Assert.Empty(GetPackageReferences(Core));

    [Fact]
    public void Application_ReferencesOnlyCore() =>
        Assert.Equal([Core], GetProjectReferences(Application));

    [Fact]
    public void Infrastructure_ReferencesOnlyCore() =>
        Assert.Equal([Core], GetProjectReferences(Infrastructure));

    [Fact]
    public void App_IsTheCompositionRoot() =>
        Assert.Equal([Application, Infrastructure], GetProjectReferences(App));

    private static string[] GetProjectReferences(string projectName) =>
        LoadProject(projectName)
            .Descendants("ProjectReference")
            .Select(reference => Path.GetFileNameWithoutExtension(
                reference.Attribute("Include")!.Value.Replace('\\', Path.DirectorySeparatorChar)))
            .Order(StringComparer.Ordinal)
            .ToArray();

    private static string[] GetPackageReferences(string projectName) =>
        LoadProject(projectName)
            .Descendants("PackageReference")
            .Select(reference => reference.Attribute("Include")!.Value)
            .ToArray();

    private static XDocument LoadProject(string projectName) =>
        XDocument.Load(SolutionLocator.GetProjectFile(projectName));
}
