namespace ScreenMarker.Core.Hotkeys;

public static class ShortcutConflictDetector
{
    public static IReadOnlyList<ShortcutConflict> DetectInternalConflicts(IReadOnlyDictionary<string, HotkeyGesture> shortcuts)
    {
        ArgumentNullException.ThrowIfNull(shortcuts);

        var firstByGesture = new Dictionary<HotkeyGesture, string>();
        var conflicts = new List<ShortcutConflict>();

        foreach (var (actionId, gesture) in shortcuts)
        {
            if (gesture == HotkeyGesture.None)
            {
                continue;
            }

            if (firstByGesture.TryGetValue(gesture, out var firstActionId))
            {
                conflicts.Add(new ShortcutConflict(firstActionId, actionId, gesture));
                continue;
            }

            firstByGesture.Add(gesture, actionId);
        }

        return conflicts;
    }
}
