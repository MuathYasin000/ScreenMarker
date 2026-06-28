using System.Windows;
using System.Windows.Media;
using ScreenMarker.Core.Drawing;

namespace ScreenMarker.Rendering.Wpf.Rendering;

public sealed class OverlayVisualHost : FrameworkElement
{
    public const int ElementsPerFinalizedLayer = 256;

    private readonly VisualCollection _children;
    private readonly List<DrawingVisual> _finalizedLayers = [];
    private readonly List<DrawingVisual> _activePreviewChunks = [];
    private readonly Dictionary<int, CachedLayer> _layerCache = [];
    private DrawingVisual? _activePreview;
    private double _cacheOriginX;
    private double _cacheOriginY;
    private bool _hasCacheOrigin;

    public OverlayVisualHost()
    {
        _children = new VisualCollection(this);
        IsHitTestVisible = false;
    }

    protected override int VisualChildrenCount => _children.Count;

    public void SetVisuals(IEnumerable<DrawingVisual> finalizedVisuals, DrawingVisual? activePreview)
    {
        ArgumentNullException.ThrowIfNull(finalizedVisuals);

        _layerCache.Clear();
        _finalizedLayers.Clear();
        _activePreviewChunks.Clear();
        _hasCacheOrigin = false;
        _children.Clear();
        _activePreview = null;

        foreach (var visual in finalizedVisuals)
        {
            _children.Add(visual);
        }

        SetActivePreview(activePreview);
    }

    public void SetDrawingElements(
        IReadOnlyList<IDrawingElement> elements,
        WpfDrawingElementRenderer renderer,
        double originX,
        double originY,
        DrawingVisual? activePreview)
    {
        ArgumentNullException.ThrowIfNull(elements);
        ArgumentNullException.ThrowIfNull(renderer);

        if (!_hasCacheOrigin || !AreClose(_cacheOriginX, originX) || !AreClose(_cacheOriginY, originY))
        {
            _layerCache.Clear();
            _cacheOriginX = originX;
            _cacheOriginY = originY;
            _hasCacheOrigin = true;
        }

        _finalizedLayers.Clear();
        var layerCount = (elements.Count + ElementsPerFinalizedLayer - 1) / ElementsPerFinalizedLayer;

        for (var layerIndex = 0; layerIndex < layerCount; layerIndex++)
        {
            var startIndex = layerIndex * ElementsPerFinalizedLayer;
            var count = Math.Min(ElementsPerFinalizedLayer, elements.Count - startIndex);
            var elementIds = CreateLayerElementIds(elements, startIndex, count);

            if (!_layerCache.TryGetValue(layerIndex, out var layer) || !layer.Matches(elementIds))
            {
                layer = new CachedLayer(elementIds, renderer.RenderBatch(elements, startIndex, count, originX, originY));
                _layerCache[layerIndex] = layer;
            }

            _finalizedLayers.Add(layer.Visual);
        }

        foreach (var layerIndex in _layerCache.Keys.Where(index => index >= layerCount).ToArray())
        {
            _layerCache.Remove(layerIndex);
        }

        RebuildChildren(activePreview);
    }

    public void SetActivePreview(DrawingVisual? activePreview)
    {
        if (ReferenceEquals(_activePreview, activePreview))
        {
            return;
        }

        if (_activePreview is not null && _children.Contains(_activePreview))
        {
            _children.Remove(_activePreview);
        }

        _activePreview = activePreview;

        if (_activePreview is not null)
        {
            _children.Add(_activePreview);
        }
    }

    public DrawingVisual RenderActivePreview(Action<DrawingContext> drawPreview)
    {
        ArgumentNullException.ThrowIfNull(drawPreview);

        _activePreview ??= new DrawingVisual();

        using (var context = _activePreview.RenderOpen())
        {
            drawPreview(context);
        }

        if (!_children.Contains(_activePreview))
        {
            _children.Add(_activePreview);
        }

        return _activePreview;
    }

    public void AppendActivePreviewChunk(DrawingVisual chunk)
    {
        ArgumentNullException.ThrowIfNull(chunk);

        _activePreviewChunks.Add(chunk);

        if (_activePreview is not null && _children.Contains(_activePreview))
        {
            _children.Remove(_activePreview);
            _children.Add(chunk);
            _children.Add(_activePreview);
            return;
        }

        _children.Add(chunk);
    }

    public void ClearActivePreview()
    {
        foreach (var chunk in _activePreviewChunks)
        {
            if (_children.Contains(chunk))
            {
                _children.Remove(chunk);
            }
        }

        _activePreviewChunks.Clear();

        if (_activePreview is null)
        {
            return;
        }

        if (_children.Contains(_activePreview))
        {
            _children.Remove(_activePreview);
        }

        using var context = _activePreview.RenderOpen();
    }

    private void RebuildChildren(DrawingVisual? activePreview)
    {
        _children.Clear();
        _activePreviewChunks.Clear();
        _activePreview = null;

        foreach (var layer in _finalizedLayers)
        {
            _children.Add(layer);
        }

        SetActivePreview(activePreview);
    }

    private static Guid[] CreateLayerElementIds(IReadOnlyList<IDrawingElement> elements, int startIndex, int count)
    {
        var elementIds = new Guid[count];
        for (var i = 0; i < count; i++)
        {
            elementIds[i] = elements[startIndex + i].Id;
        }

        return elementIds;
    }

    private static bool AreClose(double left, double right)
    {
        return Math.Abs(left - right) < 0.0001;
    }

    protected override Visual GetVisualChild(int index)
    {
        return _children[index];
    }

    private sealed class CachedLayer
    {
        public CachedLayer(Guid[] elementIds, DrawingVisual visual)
        {
            ElementIds = elementIds;
            Visual = visual;
        }

        private Guid[] ElementIds { get; }

        public DrawingVisual Visual { get; }

        public bool Matches(Guid[] elementIds)
        {
            return ElementIds.AsSpan().SequenceEqual(elementIds);
        }
    }
}
