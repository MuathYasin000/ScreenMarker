using System.Text;
using ScreenMarker.Infrastructure.Settings;

namespace ScreenMarker.Infrastructure.Diagnostics;

public sealed class DiagnosticsLogWriter : IDiagnosticsLogWriter
{
    private readonly SettingsPathProvider _settingsPathProvider;

    public DiagnosticsLogWriter(SettingsPathProvider settingsPathProvider)
    {
        _settingsPathProvider = settingsPathProvider ?? throw new ArgumentNullException(nameof(settingsPathProvider));
    }

    public string LogFilePath => Path.Combine(_settingsPathProvider.SettingsDirectory, "logs", "diagnostics.log");

    public async Task AppendEntryAsync(
        string eventName,
        IReadOnlyDictionary<string, string> properties,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(eventName))
        {
            throw new ArgumentException("Diagnostics event name is required.", nameof(eventName));
        }

        ArgumentNullException.ThrowIfNull(properties);

        foreach (var property in properties)
        {
            if (string.IsNullOrWhiteSpace(property.Key))
            {
                throw new ArgumentException("Diagnostics property names must not be empty.", nameof(properties));
            }
        }

        var logDirectory = Path.GetDirectoryName(LogFilePath)
            ?? throw new InvalidOperationException("Unable to resolve diagnostics log directory.");

        Directory.CreateDirectory(logDirectory);

        var line = FormatLine(DateTimeOffset.UtcNow, eventName, properties);
        await File.AppendAllTextAsync(
                LogFilePath,
                line + Environment.NewLine,
                Encoding.UTF8,
                cancellationToken)
            .ConfigureAwait(false);
    }

    private static string FormatLine(
        DateTimeOffset timestamp,
        string eventName,
        IReadOnlyDictionary<string, string> properties)
    {
        var formattedProperties = properties
            .OrderBy(property => property.Key, StringComparer.Ordinal)
            .Select(property => $"{Sanitize(property.Key)}={Sanitize(property.Value)}");

        return string.Join(
            '\t',
            [timestamp.ToString("O"), Sanitize(eventName), .. formattedProperties]);
    }

    private static string Sanitize(string value)
    {
        return value
            .Replace('\r', ' ')
            .Replace('\n', ' ')
            .Replace('\t', ' ');
    }
}
