namespace ScreenMarker.Infrastructure.Diagnostics;

public interface IDiagnosticsLogWriter
{
    string LogFilePath { get; }

    Task AppendEntryAsync(
        string eventName,
        IReadOnlyDictionary<string, string> properties,
        CancellationToken cancellationToken = default);
}
