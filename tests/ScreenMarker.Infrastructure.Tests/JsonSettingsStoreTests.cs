using System.Text.Json;
using ScreenMarker.Core.Application;
using ScreenMarker.Core.Settings;
using ScreenMarker.Infrastructure.Settings;
using ScreenMarker.Infrastructure.Storage;

namespace ScreenMarker.Infrastructure.Tests;

public sealed class JsonSettingsStoreTests
{
    [Fact]
    public async Task SaveAndLoadAsync_RoundTripsSettings()
    {
        using var directory = new TestTempDirectory();
        var store = CreateStore(directory.Path);
        var expected = AppSettings.CreateDefault() with
        {
            Appearance = new AppearanceSettings { PenThickness = 9 },
        };

        await store.SaveAsync(expected);
        var actual = await store.LoadAsync();

        Assert.Equal(9, actual.Appearance.PenThickness);
        Assert.Equal(AppSettings.CurrentSchemaVersion, actual.SchemaVersion);
    }

    [Fact]
    public async Task LoadAsync_RecoversFromMalformedSettingsUsingBackup()
    {
        using var directory = new TestTempDirectory();
        var store = CreateStore(directory.Path);
        var expected = AppSettings.CreateDefault() with
        {
            Appearance = new AppearanceSettings { PenThickness = 7 },
        };

        await store.SaveAsync(expected);

        var pathProvider = CreatePathProvider(directory.Path);
        await File.WriteAllTextAsync(pathProvider.SettingsFilePath, "{ malformed json");

        var actual = await store.LoadAsync();

        Assert.Equal(7, actual.Appearance.PenThickness);
    }

    [Fact]
    public void Migration_AddsCurrentSchemaVersion()
    {
        var options = SettingsJsonOptions.Create();
        var migration = new SettingsMigrationService(options);

        var settings = migration.DeserializeAndMigrate("""{"appearance":{"penThickness":5}}""");

        Assert.Equal(AppSettings.CurrentSchemaVersion, settings.SchemaVersion);
        Assert.Equal(5, settings.Appearance.PenThickness);
    }

    private static JsonSettingsStore CreateStore(string root)
    {
        var options = SettingsJsonOptions.Create();
        return new JsonSettingsStore(
            CreatePathProvider(root),
            new AppSettingsValidator(),
            new SettingsMigrationService(options),
            options);
    }

    private static SettingsPathProvider CreatePathProvider(string root)
    {
        return new SettingsPathProvider(
            new UserDataPathProvider(root),
            new ScreenMarkerIdentity("ScreenMarker", "ScreenMarkerTests", "ScreenMarker", new Version(1, 0)));
    }
}
