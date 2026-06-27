using System.Xml.Linq;

namespace ScreenMarker.Infrastructure.Tests;

public sealed class ReleaseLayoutTests
{
    [Fact]
    public void RequiredReleaseScriptsAndInstallerDefinitionExist()
    {
        var root = FindRepositoryRoot();
        var requiredFiles = new[]
        {
            "scripts/restore.ps1",
            "scripts/build.ps1",
            "scripts/test.ps1",
            "scripts/run.ps1",
            "scripts/publish-portable.ps1",
            "scripts/package-installer.ps1",
            "scripts/verify-release.ps1",
            "installer/ScreenMarker.wxs",
            "installer/README.md",
            "src/ScreenMarker.App/Assets/ScreenMarker.ico",
        };

        foreach (var relativePath in requiredFiles)
        {
            var path = Path.Combine(root, relativePath);
            Assert.True(File.Exists(path), $"Missing release file: {relativePath}");
            Assert.True(new FileInfo(path).Length > 0, $"Release file is empty: {relativePath}");
        }
    }

    [Fact]
    public void AppProject_DefinesReleaseMetadataAndIcon()
    {
        var root = FindRepositoryRoot();
        var projectPath = Path.Combine(root, "src/ScreenMarker.App/ScreenMarker.App.csproj");
        var project = XDocument.Load(projectPath);
        var properties = project.Root?.Elements("PropertyGroup").Elements()
            .ToDictionary(element => element.Name.LocalName, element => element.Value, StringComparer.OrdinalIgnoreCase)
            ?? [];

        Assert.Equal("1.0.0", properties["Version"]);
        Assert.Equal("1.0.0.0", properties["FileVersion"]);
        Assert.Equal("false", properties["IncludeSourceRevisionInInformationalVersion"]);
        Assert.Equal("ScreenMarker", properties["Product"]);
        Assert.Equal(@"Assets\ScreenMarker.ico", properties["ApplicationIcon"]);
    }

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "ScreenMarker.sln")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new InvalidOperationException("Unable to locate repository root from test output path.");
    }
}
