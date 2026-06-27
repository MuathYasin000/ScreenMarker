using System.Windows.Media;

namespace ScreenMarker.Rendering.Wpf.Diagnostics;

public sealed class WpfRenderingDiagnosticsProvider : IRenderingDiagnosticsProvider
{
    public RenderingDiagnostics Capture()
    {
        var tier = RenderCapability.Tier >> 16;
        return RenderingDiagnostics.FromWpfTierValue(tier);
    }
}
