namespace ScreenMarker.Infrastructure.Hotkeys;

public sealed record HotkeyRegistrationResult(
    bool Succeeded,
    IReadOnlyList<string> RegisteredActionIds,
    IReadOnlyList<string> LocalOnlyActionIds,
    IReadOnlyList<HotkeyRegistrationFailure> Failures)
{
    public static HotkeyRegistrationResult Success(IReadOnlyList<string> registeredActionIds, IReadOnlyList<string> localOnlyActionIds)
    {
        return new HotkeyRegistrationResult(true, registeredActionIds, localOnlyActionIds, Array.Empty<HotkeyRegistrationFailure>());
    }

    public static HotkeyRegistrationResult Failed(IReadOnlyList<HotkeyRegistrationFailure> failures)
    {
        return new HotkeyRegistrationResult(false, Array.Empty<string>(), Array.Empty<string>(), failures);
    }
}
