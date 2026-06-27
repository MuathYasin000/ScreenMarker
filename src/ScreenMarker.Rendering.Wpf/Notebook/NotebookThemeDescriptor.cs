namespace ScreenMarker.Rendering.Wpf.Notebook;

public sealed record NotebookThemeDescriptor
{
    public NotebookThemeDescriptor(
        string id,
        string displayName,
        double ruleSpacing,
        double marginOffset)
    {
        Id = string.IsNullOrWhiteSpace(id)
            ? throw new ArgumentException("Theme id is required.", nameof(id))
            : id;
        DisplayName = string.IsNullOrWhiteSpace(displayName)
            ? throw new ArgumentException("Theme display name is required.", nameof(displayName))
            : displayName;
        RuleSpacing = ruleSpacing > 0 && double.IsFinite(ruleSpacing)
            ? ruleSpacing
            : throw new ArgumentOutOfRangeException(nameof(ruleSpacing), "Rule spacing must be positive.");
        MarginOffset = marginOffset >= 0 && double.IsFinite(marginOffset)
            ? marginOffset
            : throw new ArgumentOutOfRangeException(nameof(marginOffset), "Margin offset must be non-negative.");
    }

    public string Id { get; }

    public string DisplayName { get; }

    public double RuleSpacing { get; }

    public double MarginOffset { get; }
}
