using System.Text.Json;
using ScreenMarker.Core.Application;
using ScreenMarker.Core.Hotkeys;
using ScreenMarker.Core.Settings;
using ScreenMarker.Core.Tools;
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

    [Fact]
    public void Migration_AddsMissingEraserShortcutWhenUnclaimed()
    {
        var options = SettingsJsonOptions.Create();
        var migration = new SettingsMigrationService(options);
        var legacySettings = AppSettings.CreateDefault() with
        {
            KeyboardShortcuts = new Dictionary<string, HotkeyGesture>(StringComparer.OrdinalIgnoreCase)
            {
                [ToolIds.Freehand] = HotkeyGesture.Parse("Alt+D"),
                [ToolIds.Line] = HotkeyGesture.Parse("Alt+S"),
            },
        };
        var json = JsonSerializer.Serialize(legacySettings, options);

        var settings = migration.DeserializeAndMigrate(json);

        Assert.Equal("Alt+E", settings.KeyboardShortcuts[ToolIds.Eraser].ToString());
    }

    [Fact]
    public void Migration_DoesNotAddEraserShortcutWhenAltEIsAlreadyClaimed()
    {
        var options = SettingsJsonOptions.Create();
        var migration = new SettingsMigrationService(options);
        var legacySettings = AppSettings.CreateDefault() with
        {
            KeyboardShortcuts = new Dictionary<string, HotkeyGesture>(StringComparer.OrdinalIgnoreCase)
            {
                [ToolIds.Freehand] = HotkeyGesture.Parse("Alt+D"),
                [ToolIds.Line] = HotkeyGesture.Parse("Alt+E"),
            },
        };
        var json = JsonSerializer.Serialize(legacySettings, options);

        var settings = migration.DeserializeAndMigrate(json);

        Assert.False(settings.KeyboardShortcuts.ContainsKey(ToolIds.Eraser));
        Assert.Equal("Alt+E", settings.KeyboardShortcuts[ToolIds.Line].ToString());
    }

    [Fact]
    public void Migration_RetiresAltGAndKeepsOtherBindings()
    {
        var options = SettingsJsonOptions.Create();
        var migration = new SettingsMigrationService(options);
        var original = AppSettings.CreateDefault();
        original.KeyboardShortcuts[ToolIds.Redo] = HotkeyGesture.Parse("Alt+G");
        original.KeyboardShortcuts[ToolIds.Line] = HotkeyGesture.Parse("Ctrl+Alt+G");

        var settings = migration.DeserializeAndMigrate(JsonSerializer.Serialize(original, options));

        Assert.Equal(HotkeyGesture.None, settings.KeyboardShortcuts[ToolIds.Redo]);
        Assert.Equal(HotkeyGesture.Parse("Ctrl+Alt+G"), settings.KeyboardShortcuts[ToolIds.Line]);
        Assert.Equal(HotkeyGesture.Parse("Alt+D"), settings.KeyboardShortcuts[ToolIds.Freehand]);
        Assert.Equal(HotkeyGesture.Parse("Alt+Z"), AppSettings.CreateDefaultShortcuts()[ToolIds.Redo]);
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
