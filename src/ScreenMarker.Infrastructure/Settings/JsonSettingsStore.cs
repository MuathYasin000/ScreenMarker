using System.Text;
using System.Text.Json;
using ScreenMarker.Core.Settings;

namespace ScreenMarker.Infrastructure.Settings;

public sealed class JsonSettingsStore : ISettingsStore
{
    private readonly SettingsPathProvider _pathProvider;
    private readonly AppSettingsValidator _validator;
    private readonly SettingsMigrationService _migrationService;
    private readonly JsonSerializerOptions _jsonOptions;

    public JsonSettingsStore(
        SettingsPathProvider pathProvider,
        AppSettingsValidator validator,
        SettingsMigrationService migrationService,
        JsonSerializerOptions jsonOptions)
    {
        _pathProvider = pathProvider;
        _validator = validator;
        _migrationService = migrationService;
        _jsonOptions = jsonOptions;
    }

    public async Task<AppSettings> LoadAsync(CancellationToken cancellationToken = default)
    {
        if (!File.Exists(_pathProvider.SettingsFilePath))
        {
            return AppSettings.CreateDefault();
        }

        try
        {
            return ValidateOrDefault(await ReadSettingsFileAsync(_pathProvider.SettingsFilePath, cancellationToken).ConfigureAwait(false));
        }
        catch (JsonException)
        {
            return await TryLoadBackupOrDefaultAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (IOException)
        {
            return await TryLoadBackupOrDefaultAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    public async Task SaveAsync(AppSettings settings, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(settings);

        var validation = _validator.Validate(settings);
        if (!validation.IsValid)
        {
            throw new InvalidOperationException("Settings are invalid: " + string.Join("; ", validation.Errors));
        }

        Directory.CreateDirectory(_pathProvider.SettingsDirectory);

        var json = JsonSerializer.Serialize(settings, _jsonOptions);
        var temporaryPath = Path.Combine(_pathProvider.SettingsDirectory, $"settings.{Guid.NewGuid():N}.tmp");

        await using (var stream = new FileStream(
            temporaryPath,
            FileMode.CreateNew,
            FileAccess.Write,
            FileShare.None,
            bufferSize: 16 * 1024,
            FileOptions.WriteThrough | FileOptions.Asynchronous))
        {
            var bytes = Encoding.UTF8.GetBytes(json);
            await stream.WriteAsync(bytes, cancellationToken).ConfigureAwait(false);
            await stream.FlushAsync(cancellationToken).ConfigureAwait(false);
        }

        if (File.Exists(_pathProvider.SettingsFilePath))
        {
            File.Replace(temporaryPath, _pathProvider.SettingsFilePath, _pathProvider.BackupFilePath, ignoreMetadataErrors: true);
            return;
        }

        File.Move(temporaryPath, _pathProvider.SettingsFilePath);
        File.Copy(_pathProvider.SettingsFilePath, _pathProvider.BackupFilePath, overwrite: true);
    }

    private async Task<AppSettings> TryLoadBackupOrDefaultAsync(CancellationToken cancellationToken)
    {
        if (!File.Exists(_pathProvider.BackupFilePath))
        {
            return AppSettings.CreateDefault();
        }

        try
        {
            return ValidateOrDefault(await ReadSettingsFileAsync(_pathProvider.BackupFilePath, cancellationToken).ConfigureAwait(false));
        }
        catch (JsonException)
        {
            return AppSettings.CreateDefault();
        }
        catch (IOException)
        {
            return AppSettings.CreateDefault();
        }
    }

    private async Task<AppSettings> ReadSettingsFileAsync(string path, CancellationToken cancellationToken)
    {
        var json = await File.ReadAllTextAsync(path, cancellationToken).ConfigureAwait(false);
        return _migrationService.DeserializeAndMigrate(json);
    }

    private AppSettings ValidateOrDefault(AppSettings settings)
    {
        return _validator.Validate(settings).IsValid ? settings : AppSettings.CreateDefault();
    }
}
