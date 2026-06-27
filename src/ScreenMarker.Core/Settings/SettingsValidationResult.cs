namespace ScreenMarker.Core.Settings;

public sealed record SettingsValidationResult(IReadOnlyList<string> Errors)
{
    public bool IsValid => Errors.Count == 0;

    public static SettingsValidationResult Success { get; } = new(Array.Empty<string>());
}
