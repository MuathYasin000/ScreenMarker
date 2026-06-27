using System.Text.Json;
using System.Text.Json.Nodes;
using ScreenMarker.Core.Settings;

namespace ScreenMarker.Infrastructure.Settings;

public sealed class SettingsMigrationService
{
    private readonly JsonSerializerOptions _jsonOptions;

    public SettingsMigrationService(JsonSerializerOptions jsonOptions)
    {
        _jsonOptions = jsonOptions;
    }

    public AppSettings DeserializeAndMigrate(string json)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(json);

        var node = JsonNode.Parse(json) as JsonObject
            ?? throw new JsonException("Settings root must be a JSON object.");

        var schemaVersion = node.TryGetPropertyValue("schemaVersion", out var versionNode)
            ? versionNode?.GetValue<int>() ?? 0
            : 0;

        if (schemaVersion < AppSettings.CurrentSchemaVersion)
        {
            node["schemaVersion"] = AppSettings.CurrentSchemaVersion;
        }

        var settings = node.Deserialize<AppSettings>(_jsonOptions)
            ?? throw new JsonException("Settings JSON did not produce a settings object.");

        return settings with { SchemaVersion = AppSettings.CurrentSchemaVersion };
    }
}
