namespace ScreenMarker.Rendering.Wpf.Notebook;

public sealed class NotebookThemeRegistry
{
    private readonly Dictionary<string, INotebookTheme> _themes;

    public NotebookThemeRegistry(IEnumerable<INotebookTheme> themes)
    {
        ArgumentNullException.ThrowIfNull(themes);

        _themes = new Dictionary<string, INotebookTheme>(StringComparer.OrdinalIgnoreCase);

        foreach (var theme in themes)
        {
            ArgumentNullException.ThrowIfNull(theme);

            if (!_themes.TryAdd(theme.Descriptor.Id, theme))
            {
                throw new InvalidOperationException($"Notebook theme '{theme.Descriptor.Id}' is registered more than once.");
            }
        }

        if (_themes.Count == 0)
        {
            throw new ArgumentException("At least one notebook theme is required.", nameof(themes));
        }
    }

    public IReadOnlyCollection<NotebookThemeDescriptor> Themes => _themes.Values
        .Select(theme => theme.Descriptor)
        .OrderBy(descriptor => descriptor.DisplayName, StringComparer.OrdinalIgnoreCase)
        .ToArray();

    public INotebookTheme GetRequired(string themeId)
    {
        if (string.IsNullOrWhiteSpace(themeId))
        {
            throw new ArgumentException("Theme id is required.", nameof(themeId));
        }

        if (_themes.TryGetValue(themeId, out var theme))
        {
            return theme;
        }

        throw new KeyNotFoundException($"Notebook theme '{themeId}' is not registered.");
    }

    public static NotebookThemeRegistry CreateDefault()
    {
        return new NotebookThemeRegistry([new DefaultRuledNotebookTheme()]);
    }
}
