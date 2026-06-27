using ScreenMarker.Core.Application;
using ScreenMarker.Infrastructure.Diagnostics;
using ScreenMarker.Infrastructure.Settings;
using ScreenMarker.Infrastructure.Storage;

namespace ScreenMarker.Infrastructure.Tests;

public sealed class DiagnosticsLogWriterTests
{
    [Fact]
    public async Task AppendEntryAsync_CreatesLogFileAndSanitizesValues()
    {
        using var tempDirectory = new TestTempDirectory();
        var settingsPathProvider = new SettingsPathProvider(
            new FixedUserDataPathProvider(tempDirectory.Path),
            new ScreenMarkerIdentity(
                ProductName: "ScreenMarker",
                CompanyName: "TestCompany",
                SettingsDirectoryName: "TestProduct",
                Version: new Version(1, 0, 0)));
        var writer = new DiagnosticsLogWriter(settingsPathProvider);

        await writer.AppendEntryAsync(
            "startup",
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["zeta"] = "last",
                ["alpha"] = "value\r\nwith\ttabs",
            });

        var contents = await File.ReadAllTextAsync(writer.LogFilePath);

        Assert.True(File.Exists(writer.LogFilePath));
        Assert.Contains("\tstartup\t", contents);
        Assert.Contains("alpha=value  with tabs", contents);
        Assert.Contains("zeta=last", contents);
        Assert.Single(contents.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries));
    }

    private sealed class FixedUserDataPathProvider : IUserDataPathProvider
    {
        private readonly string _basePath;

        public FixedUserDataPathProvider(string basePath)
        {
            _basePath = basePath;
        }

        public string GetApplicationDataDirectory(ScreenMarkerIdentity screenMarkerIdentity)
        {
            return Path.Combine(
                _basePath,
                screenMarkerIdentity.CompanyName,
                screenMarkerIdentity.SettingsDirectoryName);
        }
    }
}
