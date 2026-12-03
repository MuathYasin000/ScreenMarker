using System.Xml.Linq;

namespace ScreenMarker.Infrastructure.Tests;

public sealed class ReleaseLayoutTests
{
    [Fact]
    public void RequiredReleaseScriptsAndInstallerDefinitionExist()
    {
        var root = FindRepositoryRoot();
        var requiredFiles = new[]
        {
            "scripts/restore.ps1",
            "scripts/build.ps1",
            "scripts/test.ps1",
            "scripts/run.ps1",
            "scripts/publish-portable.ps1",
            "scripts/package-installer.ps1",
            "scripts/verify-release.ps1",
            "scripts/generate-visual-assets.ps1",
            "installer/ScreenMarker.wxs",
            "installer/README.md",
            "src/ScreenMarker.App/Assets/ScreenMarker.ico",
            "src/ScreenMarker.App/Assets/ScreenMarkerIconMaster.png",
            "src/ScreenMarker.Rendering.Wpf/Assets/Arrow.cur",
            "src/ScreenMarker.Rendering.Wpf/Assets/Eraser.cur",
            "src/ScreenMarker.Rendering.Wpf/Assets/Line.cur",
            "src/ScreenMarker.Rendering.Wpf/Assets/Pen.cur",
            "src/ScreenMarker.Rendering.Wpf/Assets/Rectangle.cur",
        };

        foreach (var relativePath in requiredFiles)
        {
            var path = Path.Combine(root, relativePath);
            Assert.True(File.Exists(path), $"Missing release file: {relativePath}");
            Assert.True(new FileInfo(path).Length > 0, $"Release file is empty: {relativePath}");
        }
    }

    [Fact]
    public void AppProject_DefinesReleaseMetadataAndIcon()
    {
        var root = FindRepositoryRoot();
        var projectPath = Path.Combine(root, "src/ScreenMarker.App/ScreenMarker.App.csproj");
        var project = XDocument.Load(projectPath);
        var properties = project.Root?.Elements("PropertyGroup").Elements()
            .ToDictionary(element => element.Name.LocalName, element => element.Value, StringComparer.OrdinalIgnoreCase)
            ?? [];

        Assert.Equal("1.0.0", properties["Version"]);
        Assert.Equal("1.0.0.0", properties["FileVersion"]);
        Assert.Equal("false", properties["IncludeSourceRevisionInInformationalVersion"]);
        Assert.Equal("Markio", properties["Product"]);
        Assert.Equal("Markio", properties["AssemblyTitle"]);
        Assert.Equal(@"Assets\ScreenMarker.ico", properties["ApplicationIcon"]);
    }

    [Fact]
    public void AppIcon_IsLoadableMultiSizeIcon()
    {
        var root = FindRepositoryRoot();
        var iconPath = Path.Combine(root, "src/ScreenMarker.App/Assets/ScreenMarker.ico");
        var bytes = File.ReadAllBytes(iconPath);
        var count = ReadUInt16(bytes, offset: 4);
        var sizes = Enumerable.Range(0, count)
            .Select(index =>
            {
                var size = bytes[6 + (index * 16)];
                return size == 0 ? 256 : size;
            })
            .ToArray();

        Assert.Equal(0, ReadUInt16(bytes, offset: 0));
        Assert.Equal(1, ReadUInt16(bytes, offset: 2));
        Assert.Equal(9, count);
        Assert.Contains(16, sizes);
        Assert.Contains(20, sizes);
        Assert.Contains(24, sizes);
        Assert.Contains(32, sizes);
        Assert.Contains(40, sizes);
        Assert.Contains(48, sizes);
        Assert.Contains(64, sizes);
        Assert.Contains(128, sizes);
        Assert.Contains(256, sizes);
    }

    [Fact]
    public void ToolCursors_AreEmbeddedDpiAwareAndUseExpectedHotspots()
    {
        var root = FindRepositoryRoot();
        var expectedSizes = new[] { 32, 48, 64 };
        var expectedCursors = new Dictionary<string, (ushort HotspotX, ushort HotspotY)>
        {
            ["Arrow.cur"] = (24, 7),
            ["Eraser.cur"] = (5, 25),
            ["Line.cur"] = (5, 26),
            ["Pen.cur"] = (5, 27),
            ["Rectangle.cur"] = (7, 24),
        };
        var project = File.ReadAllText(Path.Combine(root, "src/ScreenMarker.Rendering.Wpf/ScreenMarker.Rendering.Wpf.csproj"));
        var controller = File.ReadAllText(Path.Combine(root, "src/ScreenMarker.Rendering.Wpf/Input/OverlayDrawingController.cs"));

        foreach (var (fileName, hotspot) in expectedCursors)
        {
            var cursorPath = Path.Combine(root, "src/ScreenMarker.Rendering.Wpf/Assets", fileName);
            var cursorBytes = File.ReadAllBytes(cursorPath);

            Assert.Equal(0, ReadUInt16(cursorBytes, offset: 0));
            Assert.Equal(2, ReadUInt16(cursorBytes, offset: 2));
            Assert.Equal(expectedSizes.Length, ReadUInt16(cursorBytes, offset: 4));

            for (var index = 0; index < expectedSizes.Length; index++)
            {
                var entryOffset = 6 + (index * 16);
                var size = cursorBytes[entryOffset] == 0 ? 256 : cursorBytes[entryOffset];
                var height = cursorBytes[entryOffset + 1] == 0 ? 256 : cursorBytes[entryOffset + 1];
                var scale = size / 32d;
                var expectedHotspotX = (ushort)Math.Round(hotspot.HotspotX * scale, MidpointRounding.AwayFromZero);
                var expectedHotspotY = (ushort)Math.Round(hotspot.HotspotY * scale, MidpointRounding.AwayFromZero);
                var imageLength = checked((int)BitConverter.ToUInt32(cursorBytes, entryOffset + 8));
                var imageOffset = checked((int)BitConverter.ToUInt32(cursorBytes, entryOffset + 12));

                Assert.Equal(expectedSizes[index], size);
                Assert.Equal(expectedSizes[index], height);
                Assert.Equal(expectedHotspotX, ReadUInt16(cursorBytes, entryOffset + 4));
                Assert.Equal(expectedHotspotY, ReadUInt16(cursorBytes, entryOffset + 6));
                Assert.True(imageLength > 0);
                Assert.True(imageOffset + imageLength <= cursorBytes.Length);
                Assert.Equal(0x89, cursorBytes[imageOffset]);
                Assert.Equal((byte)'P', cursorBytes[imageOffset + 1]);
                Assert.Equal((byte)'N', cursorBytes[imageOffset + 2]);
                Assert.Equal((byte)'G', cursorBytes[imageOffset + 3]);
            }
        }

        Assert.Contains("EmbeddedResource Include=\"Assets\\*.cur\"", project, StringComparison.Ordinal);
        Assert.Contains("PenCursorResourceName", controller, StringComparison.Ordinal);
        Assert.Contains("EraserCursorResourceName", controller, StringComparison.Ordinal);
        Assert.Contains("LineCursorResourceName", controller, StringComparison.Ordinal);
        Assert.Contains("ArrowCursorResourceName", controller, StringComparison.Ordinal);
        Assert.Contains("RectangleCursorResourceName", controller, StringComparison.Ordinal);
        Assert.Contains("OverlayToolMode.Freehand => PenCursor.Value", controller, StringComparison.Ordinal);
        Assert.Contains("OverlayToolMode.Eraser => EraserCursor.Value", controller, StringComparison.Ordinal);
        Assert.Contains("OverlayToolMode.Line => LineCursor.Value", controller, StringComparison.Ordinal);
        Assert.Contains("OverlayToolMode.Arrow => ArrowCursor.Value", controller, StringComparison.Ordinal);
        Assert.Contains("OverlayToolMode.Rectangle => RectangleCursor.Value", controller, StringComparison.Ordinal);
        Assert.Contains("_ when IsNotebookModeEnabled => PenCursor.Value", controller, StringComparison.Ordinal);
    }

    [Fact]
    public void WheelLayout_ShowsAllDrawingControlsAndOpensSettings()
    {
        var root = FindRepositoryRoot();
        var wheel = File.ReadAllText(Path.Combine(root, "src/ScreenMarker.App/Navigation/NavigationWheel.xaml"));
        var segments = File.ReadAllText(Path.Combine(root, "src/ScreenMarker.App/Navigation/NavigationWheel.xaml.cs"));
        var gesture = File.ReadAllText(Path.Combine(root, "src/ScreenMarker.App/Native/HoldAltGesture.cs"));

        Assert.DoesNotContain("<ScrollViewer", wheel, StringComparison.Ordinal);
        Assert.Contains("AutomationProperties.Name", wheel, StringComparison.Ordinal);
        Assert.Contains("ItemsSource=\"{Binding ColorPalette}\"", wheel, StringComparison.Ordinal);
        Assert.Contains("ItemsSource=\"{Binding ThicknessPalette}\"", wheel, StringComparison.Ordinal);
        Assert.Contains("ThicknessCommand", wheel, StringComparison.Ordinal);
        Assert.Contains("SettingsCommand", wheel, StringComparison.Ordinal);
        Assert.Contains("UndoCommand", wheel, StringComparison.Ordinal);
        Assert.Contains("RedoCommand", wheel, StringComparison.Ordinal);
        Assert.Contains("ClearCommand", wheel, StringComparison.Ordinal);
        Assert.Contains("ExitDrawingCommand", wheel, StringComparison.Ordinal);
        Assert.Contains("model.EraserCommand", segments, StringComparison.Ordinal);
        Assert.Contains("CreateSegment", segments, StringComparison.Ordinal);
        Assert.Contains("CallNextHookEx", gesture, StringComparison.Ordinal);
    }

    [Fact]
    public void VisualTheme_UsesSharedGlassResourcesForWheelAndShell()
    {
        var root = FindRepositoryRoot();
        var mainWindow = File.ReadAllText(Path.Combine(root, "src/ScreenMarker.App/MainWindow.xaml"));
        var wheel = File.ReadAllText(Path.Combine(root, "src/ScreenMarker.App/Navigation/NavigationWheel.xaml"));
        var theme = File.ReadAllText(Path.Combine(root, "src/ScreenMarker.App/Themes/LiquidGlass.xaml"));

        Assert.Contains("navigation:NavigationWheel", mainWindow, StringComparison.Ordinal);
        Assert.Contains("ShowActivated=\"False\"", mainWindow, StringComparison.Ordinal);
        Assert.Contains("DynamicResource GlassSliceBrush", wheel, StringComparison.Ordinal);
        Assert.Contains("DynamicResource GlassEdgeBrush", wheel, StringComparison.Ordinal);
        Assert.Contains("GlassSpecularBrush", theme, StringComparison.Ordinal);
        Assert.Contains("Segoe UI Variable", theme, StringComparison.Ordinal);
    }

    [Fact]
    public void TrayIconService_UsesScreenMarkerIcon()
    {
        var root = FindRepositoryRoot();
        var traySource = File.ReadAllText(Path.Combine(root, "src/ScreenMarker.App/Tray/TrayIconService.cs"));
        var project = File.ReadAllText(Path.Combine(root, "src/ScreenMarker.App/ScreenMarker.App.csproj"));

        Assert.Contains("ScreenMarker.ico", traySource, StringComparison.Ordinal);
        Assert.Contains("ExtractAssociatedIcon", traySource, StringComparison.Ordinal);
        Assert.Contains("CopyToOutputDirectory", project, StringComparison.Ordinal);
    }

    [Fact]
    public void SettingsSurface_IsEmbeddedInNavigationWindow()
    {
        var root = FindRepositoryRoot();
        var mainWindow = File.ReadAllText(Path.Combine(root, "src/ScreenMarker.App/MainWindow.xaml"));
        var codeBehind = File.ReadAllText(Path.Combine(root, "src/ScreenMarker.App/MainWindow.xaml.cs"));
        var host = File.ReadAllText(Path.Combine(root, "src/ScreenMarker.App/Composition/ScreenMarkerHost.cs"));

        Assert.Contains("x:Name=\"SettingsContent\"", mainWindow, StringComparison.Ordinal);
        Assert.Contains("SettingsContent.Content ??= new SettingsPanel", codeBehind, StringComparison.Ordinal);
        Assert.DoesNotContain("SettingsWindowService", host, StringComparison.Ordinal);
        Assert.DoesNotContain("SettingsWindow", host, StringComparison.Ordinal);
        Assert.False(File.Exists(Path.Combine(root, "src/ScreenMarker.App/Settings/SettingsWindow.xaml")));
        Assert.False(File.Exists(Path.Combine(root, "src/ScreenMarker.App/Settings/SettingsWindowService.cs")));
    }

    [Fact]
    public void DrawingPreview_UsesConfigured144FrameRateDefault()
    {
        var root = FindRepositoryRoot();
        var controller = File.ReadAllText(Path.Combine(root, "src/ScreenMarker.Rendering.Wpf/Input/OverlayDrawingController.cs"));
        var startup = File.ReadAllText(Path.Combine(root, "src/ScreenMarker.App/App.xaml.cs"));
        var settings = File.ReadAllText(Path.Combine(root, "src/ScreenMarker.App/Settings/SettingsViewModel.cs"));

        Assert.Contains("DefaultPreviewFrameRate = 144", controller, StringComparison.Ordinal);
        Assert.Contains("ConfigurePreviewFrameRate(appSettings.Rendering.ActiveFrameRateLimit)", startup, StringComparison.Ordinal);
        Assert.Contains("ConfigurePreviewFrameRate(settings.Rendering.ActiveFrameRateLimit)", settings, StringComparison.Ordinal);
    }

    [Fact]
    public void FreehandPreview_UsesChunkedTailRendering()
    {
        var root = FindRepositoryRoot();
        var controller = File.ReadAllText(Path.Combine(root, "src/ScreenMarker.Rendering.Wpf/Input/OverlayDrawingController.cs"));
        var renderer = File.ReadAllText(Path.Combine(root, "src/ScreenMarker.Rendering.Wpf/Rendering/WpfDrawingElementRenderer.cs"));
        var host = File.ReadAllText(Path.Combine(root, "src/ScreenMarker.Rendering.Wpf/Rendering/OverlayVisualHost.cs"));

        Assert.Contains("FreehandPreviewChunkPointCount = 128", controller, StringComparison.Ordinal);
        Assert.Contains("FreehandPreviewTailPointCount = 32", controller, StringComparison.Ordinal);
        Assert.Contains("CommitFreehandPreviewChunks(window)", controller, StringComparison.Ordinal);
        Assert.Contains("AppendActivePreviewChunk(chunk)", controller, StringComparison.Ordinal);
        Assert.Contains("DrawStrokePreviewSegment", controller, StringComparison.Ordinal);
        Assert.Contains("RenderStrokePreviewSegment", renderer, StringComparison.Ordinal);
        Assert.Contains("AppendActivePreviewChunk", host, StringComparison.Ordinal);
    }

    [Fact]
    public void InputSensitivity_UsesLocalShortcutFallbackFocusRestorationAndSinglePointDots()
    {
        var root = FindRepositoryRoot();
        var mainWindow = File.ReadAllText(Path.Combine(root, "src/ScreenMarker.App/MainWindow.xaml.cs"));
        var hotkeyService = File.ReadAllText(Path.Combine(root, "src/ScreenMarker.Infrastructure/Hotkeys/GlobalHotkeyService.cs"));
        var toolbarNative = File.ReadAllText(Path.Combine(root, "src/ScreenMarker.App/Native/WindowZOrderService.cs"));
        var controller = File.ReadAllText(Path.Combine(root, "src/ScreenMarker.Rendering.Wpf/Input/OverlayDrawingController.cs"));
        var renderer = File.ReadAllText(Path.Combine(root, "src/ScreenMarker.Rendering.Wpf/Rendering/WpfDrawingElementRenderer.cs"));

        Assert.Contains("TryHandleLocalKeyboardMessage", mainWindow, StringComparison.Ordinal);
        Assert.Contains("TryFindActionForGesture", mainWindow, StringComparison.Ordinal);
        Assert.Contains("InputCaptureStateChanged", mainWindow, StringComparison.Ordinal);
        Assert.Contains("TrySetEnabled", mainWindow, StringComparison.Ordinal);
        Assert.Contains("OnEscapeKeyCaptured", mainWindow, StringComparison.Ordinal);
        Assert.Contains("OnPreviewGotKeyboardFocus", mainWindow, StringComparison.Ordinal);
        Assert.Contains("IsShortcutCaptureElement", mainWindow, StringComparison.Ordinal);
        Assert.Contains("WmActivate", mainWindow, StringComparison.Ordinal);
        Assert.Contains("CaptureExternalForegroundWindow", mainWindow, StringComparison.Ordinal);
        Assert.Contains("RestoreForegroundWindowAfterInput", mainWindow, StringComparison.Ordinal);
        Assert.Contains("TryRestoreForegroundWindow", mainWindow, StringComparison.Ordinal);
        Assert.Contains("UpdateNavigationActivationBehavior", mainWindow, StringComparison.Ordinal);
        Assert.Contains("SetActivationEnabled", toolbarNative, StringComparison.Ordinal);
        Assert.Contains("ExtendedStyleNoActivate", toolbarNative, StringComparison.Ordinal);
        Assert.Contains("_drawingController.ExitDrawingMode();", mainWindow, StringComparison.Ordinal);
        Assert.Contains("NoRepeatModifier", hotkeyService, StringComparison.Ordinal);
        Assert.DoesNotContain("AltModifier | NoRepeatModifier", hotkeyService, StringComparison.Ordinal);
        Assert.Contains("RenderPreview(window)", controller, StringComparison.Ordinal);
        Assert.Contains("DrawEllipse", renderer, StringComparison.Ordinal);
    }

    [Fact]
    public void MouseWheel_AdjustsPenThicknessFromNavigationAndOverlay()
    {
        var root = FindRepositoryRoot();
        var mainWindow = File.ReadAllText(Path.Combine(root, "src/ScreenMarker.App/MainWindow.xaml.cs"));
        var viewModel = File.ReadAllText(Path.Combine(root, "src/ScreenMarker.App/ViewModels/MainViewModel.cs"));
        var controller = File.ReadAllText(Path.Combine(root, "src/ScreenMarker.Rendering.Wpf/Input/OverlayDrawingController.cs"));
        var controllerInterface = File.ReadAllText(Path.Combine(root, "src/ScreenMarker.Rendering.Wpf/Input/IOverlayDrawingController.cs"));

        Assert.Contains("AdjustDrawingThicknessByWheelDelta", controllerInterface, StringComparison.Ordinal);
        Assert.Contains("MinimumDrawingThickness = 1", controller, StringComparison.Ordinal);
        Assert.Contains("MaximumDrawingThickness = 96", controller, StringComparison.Ordinal);
        Assert.Contains("MouseWheelThicknessStep = 1", controller, StringComparison.Ordinal);
        Assert.Contains("Mouse.MouseWheelDeltaForOneLine", controller, StringComparison.Ordinal);
        Assert.Contains("window.MouseWheel += OnMouseWheel", controller, StringComparison.Ordinal);
        Assert.Contains("window.MouseWheel -= OnMouseWheel", controller, StringComparison.Ordinal);
        Assert.Contains("RenderPreview(_activeWindow)", controller, StringComparison.Ordinal);
        Assert.Contains("AdjustThicknessFromMouseWheel", viewModel, StringComparison.Ordinal);
        Assert.Contains("OnPreviewMouseWheel", mainWindow, StringComparison.Ordinal);
        Assert.Contains("!_viewModel.IsSettingsPanelOpen && _viewModel.AdjustThicknessFromMouseWheel", mainWindow, StringComparison.Ordinal);
    }

    [Fact]
    public void EraserTool_IsRegisteredAndRoutedToController()
    {
        var root = FindRepositoryRoot();
        var toolIds = File.ReadAllText(Path.Combine(root, "src/ScreenMarker.Core/Tools/ToolIds.cs"));
        var registry = File.ReadAllText(Path.Combine(root, "src/ScreenMarker.Core/Tools/ToolRegistry.cs"));
        var controller = File.ReadAllText(Path.Combine(root, "src/ScreenMarker.Rendering.Wpf/Input/OverlayDrawingController.cs"));
        var viewModel = File.ReadAllText(Path.Combine(root, "src/ScreenMarker.App/ViewModels/MainViewModel.cs"));
        var mainWindow = File.ReadAllText(Path.Combine(root, "src/ScreenMarker.App/MainWindow.xaml.cs"));

        Assert.Contains("Eraser = \"eraser\"", toolIds, StringComparison.Ordinal);
        Assert.Contains("ToolIds.Eraser", registry, StringComparison.Ordinal);
        Assert.Contains("ActivateEraser", controller, StringComparison.Ordinal);
        Assert.Contains("EraserCommand", viewModel, StringComparison.Ordinal);
        Assert.Contains("case ToolIds.Eraser", mainWindow, StringComparison.Ordinal);
    }

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "ScreenMarker.sln")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new InvalidOperationException("Unable to locate repository root from test output path.");
    }

    private static ushort ReadUInt16(byte[] bytes, int offset)
    {
        return BitConverter.ToUInt16(bytes, offset);
    }
}
