namespace ScreenMarker.Infrastructure.Startup;

public interface IStartupRegistry
{
    string? GetValue(string valueName);

    void SetValue(string valueName, string command);

    void DeleteValue(string valueName);
}
