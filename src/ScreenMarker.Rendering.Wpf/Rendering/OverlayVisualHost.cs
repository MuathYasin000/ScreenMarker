using System.Windows;
using System.Windows.Media;

namespace ScreenMarker.Rendering.Wpf.Rendering;

public sealed class OverlayVisualHost : FrameworkElement
{
    private readonly VisualCollection _children;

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

        foreach (var visual in finalizedVisuals)
        {
            _children.Add(visual);
        }

        if (activePreview is not null)
        {
            _children.Add(activePreview);
        }
    }

    protected override Visual GetVisualChild(int index)
    {
        return _children[index];
    }
}
