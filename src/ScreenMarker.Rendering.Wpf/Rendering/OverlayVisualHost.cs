using System.Windows;
using System.Windows.Media;

namespace ScreenMarker.Rendering.Wpf.Rendering;

public sealed class OverlayVisualHost : FrameworkElement
{
    private readonly VisualCollection _children;
    private DrawingVisual? _activePreview;

    public OverlayVisualHost()
    {
        _children = new VisualCollection(this);
        IsHitTestVisible = false;
    }

    protected override int VisualChildrenCount => _children.Count;

    public void SetVisuals(IEnumerable<DrawingVisual> finalizedVisuals, DrawingVisual? activePreview)
    {
        ArgumentNullException.ThrowIfNull(finalizedVisuals);

        _children.Clear();
        _activePreview = null;

        foreach (var visual in finalizedVisuals)
        {
            _children.Add(visual);
        }

        SetActivePreview(activePreview);
    }

    public void SetActivePreview(DrawingVisual? activePreview)
    {
        if (_activePreview is not null)
        {
            _children.Remove(_activePreview);
        }

        _activePreview = activePreview;

        if (_activePreview is not null)
        {
            _children.Add(_activePreview);
        }
    }

    protected override Visual GetVisualChild(int index)
    {
        return _children[index];
    }
}
