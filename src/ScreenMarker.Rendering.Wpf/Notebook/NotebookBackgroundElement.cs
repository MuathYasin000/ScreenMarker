using System.Windows;
using System.Windows.Media;

namespace ScreenMarker.Rendering.Wpf.Notebook;

public sealed class NotebookBackgroundElement : FrameworkElement
{
    private INotebookTheme? _theme;

    public NotebookBackgroundElement()
    {
        IsHitTestVisible = false;
    }

    public bool IsNotebookVisible { get; private set; }

    public void SetNotebook(bool isVisible, INotebookTheme? theme)
    {
        if (isVisible && theme is null)
        {
            throw new ArgumentNullException(nameof(theme), "A notebook theme is required when notebook mode is visible.");
        }

        IsNotebookVisible = isVisible;
        _theme = isVisible ? theme : null;
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        base.OnRender(drawingContext);

        if (IsNotebookVisible && _theme is not null)
        {
            _theme.Draw(drawingContext, RenderSize);
        }
    }
}
