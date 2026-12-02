namespace ScreenMarker.Core.Hotkeys;

public sealed record HotkeyGesture(HotkeyKey Key, HotkeyModifiers Modifiers)
{
    public static HotkeyGesture None { get; } = new(HotkeyKey.None, HotkeyModifiers.None);

    public bool IsGlobal => Key != HotkeyKey.None && Key != HotkeyKey.Escape && Modifiers != HotkeyModifiers.None;

    public bool IsRetired => Key == HotkeyKey.G && Modifiers == HotkeyModifiers.Alt;

    public override string ToString()
    {
        if (Key == HotkeyKey.None)
        {
            return "None";
        }

        var parts = new List<string>();
        if (Modifiers.HasFlag(HotkeyModifiers.Control))
        {
            parts.Add("Ctrl");
        }

        if (Modifiers.HasFlag(HotkeyModifiers.Alt))
        {
            parts.Add("Alt");
        }

        if (Modifiers.HasFlag(HotkeyModifiers.Shift))
        {
            parts.Add("Shift");
        }

        if (Modifiers.HasFlag(HotkeyModifiers.Windows))
        {
            parts.Add("Win");
        }

        parts.Add(FormatKey(Key));
        return string.Join("+", parts);
    }

    public static HotkeyGesture Parse(string value)
    {
        if (!TryParse(value, out var gesture))
        {
            throw new FormatException($"'{value}' is not a valid hotkey gesture.");
        }

        return gesture;
    }

    public static bool TryParse(string value, out HotkeyGesture gesture)
    {
        gesture = None;

        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        var trimmed = value.Trim();
        if (string.Equals(trimmed, "None", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        var modifiers = HotkeyModifiers.None;
        var key = HotkeyKey.None;
        var parts = trimmed.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        foreach (var part in parts)
        {
            if (TryParseModifier(part, out var modifier))
            {
                modifiers |= modifier;
                continue;
            }

            if (key != HotkeyKey.None || !TryParseKey(part, out key))
            {
                return false;
            }
        }

        if (key == HotkeyKey.None)
        {
            return false;
        }

        gesture = new HotkeyGesture(key, modifiers);
        return true;
    }

    private static bool TryParseModifier(string value, out HotkeyModifiers modifier)
    {
        modifier = value.ToUpperInvariant() switch
        {
            "ALT" => HotkeyModifiers.Alt,
            "CTRL" or "CONTROL" => HotkeyModifiers.Control,
            "SHIFT" => HotkeyModifiers.Shift,
            "WIN" or "WINDOWS" => HotkeyModifiers.Windows,
            _ => HotkeyModifiers.None,
        };

        return modifier != HotkeyModifiers.None;
    }

    private static bool TryParseKey(string value, out HotkeyKey key)
    {
        var normalized = value.Trim().Replace(" ", string.Empty, StringComparison.Ordinal).ToUpperInvariant();

        if (normalized.Length == 1 && normalized[0] is >= 'A' and <= 'Z')
        {
            key = Enum.Parse<HotkeyKey>(normalized);
            return true;
        }

        if (normalized.Length == 1 && normalized[0] is >= '0' and <= '9')
        {
            key = Enum.Parse<HotkeyKey>("D" + normalized);
            return true;
        }

        if (normalized.StartsWith("NUMPAD", StringComparison.Ordinal))
        {
            normalized = "NumPad" + normalized["NUMPAD".Length..];
        }

        return Enum.TryParse(normalized, ignoreCase: true, out key) && key != HotkeyKey.None;
    }

    private static string FormatKey(HotkeyKey key)
    {
        return key switch
        {
            HotkeyKey.D0 => "0",
            HotkeyKey.D1 => "1",
            HotkeyKey.D2 => "2",
            HotkeyKey.D3 => "3",
            HotkeyKey.D4 => "4",
            HotkeyKey.D5 => "5",
            HotkeyKey.D6 => "6",
            HotkeyKey.D7 => "7",
            HotkeyKey.D8 => "8",
            HotkeyKey.D9 => "9",
            _ => key.ToString(),
        };
    }
}
