using System.ComponentModel;
using CGrapher.Core.Camera;
using CGrapher.Core.Geometry;
using CGrapher.Core.Model;
using CGrapher.Core.Palette;
using CGrapher.Core.Settings;

namespace CGrapher.Core.Tests;

public sealed class SettingsTests
{
    [Fact]
    public void DefaultsMatchTheDesign()
    {
        var settings = new EditorSettings();

        Assert.Equal(EditorTheme.System, settings.Theme);
        Assert.Equal(EditorWheelMode.Pan, settings.WheelMode);
        Assert.True(settings.ShowCanvasDots);
        Assert.True(settings.SnapToGrid);
        Assert.True(settings.SmartGuides);
        Assert.Equal(DiagramRouting.Elbow, settings.DefaultWireRouting);
        Assert.True(settings.MinimapVisible);
        Assert.True(settings.PropertiesPaneVisible);
        Assert.Equal(("Segoe UI Variable Text", 14d), (settings.DefaultFontFamily, settings.DefaultFontSize));
        Assert.Same(DiagramTextMetrics.Default, settings.TextMetrics);
    }

    [Fact]
    public void DefaultFontSizeClampsToTheRangeAndRejectsNonFiniteValues()
    {
        var settings = new EditorSettings();

        settings.DefaultFontSize = 2;
        Assert.Equal(EditorSettings.MinFontSize, settings.DefaultFontSize);
        settings.DefaultFontSize = 400;
        Assert.Equal(EditorSettings.MaxFontSize, settings.DefaultFontSize);
        settings.DefaultFontSize = 15.5;
        Assert.Equal(15.5, settings.DefaultFontSize);

        Assert.Equal((DiagramTextStyle.MinFontSize, DiagramTextStyle.MaxFontSize), (EditorSettings.MinFontSize, EditorSettings.MaxFontSize));
        Assert.Throws<ArgumentOutOfRangeException>(() => settings.DefaultFontSize = double.NaN);
        Assert.Throws<ArgumentException>(() => settings.DefaultFontFamily = " ");
        Assert.Equal(15.5, settings.DefaultFontSize);
        Assert.Equal("Segoe UI Variable Text", settings.DefaultFontFamily);
    }

    [Fact]
    public void DefaultFontChangesReplaceTheTextMetricsBeforeNotifying()
    {
        var settings = new EditorSettings();
        var seen = new List<(string? Property, string Family, double Size)>();
        settings.PropertyChanged += (_, args) => seen.Add((args.PropertyName, settings.TextMetrics.DefaultFamily, settings.TextMetrics.DefaultSize));

        settings.DefaultFontSize = 18;
        settings.DefaultFontSize = 18;
        settings.DefaultFontFamily = "Georgia";
        settings.DefaultFontSize = 100;
        settings.DefaultFontSize = 72;

        Assert.Equal(
            [(nameof(EditorSettings.DefaultFontSize), "Segoe UI Variable Text", 18d), (nameof(EditorSettings.DefaultFontFamily), "Georgia", 18d), (nameof(EditorSettings.DefaultFontSize), "Georgia", 72d)],
            seen);
        Assert.Equal(72 * 12 / 14d, settings.TextMetrics.DefaultSizeOf(DiagramTextRole.WireLabel), 9);
    }

    [Fact]
    public void SettingsRaisePropertyChangedOnlyForRealChanges()
    {
        var settings = new EditorSettings();
        var changed = new List<string?>();
        settings.PropertyChanged += (_, args) => changed.Add(args.PropertyName);

        settings.SnapToGrid = true;
        settings.SnapToGrid = false;
        settings.Theme = EditorTheme.Dark;

        Assert.Equal([nameof(EditorSettings.SnapToGrid), nameof(EditorSettings.Theme)], changed);
    }

    [Theory]
    [InlineData(EditorTheme.Light, true, PaletteTheme.Light)]
    [InlineData(EditorTheme.Dark, false, PaletteTheme.Dark)]
    [InlineData(EditorTheme.System, true, PaletteTheme.Dark)]
    [InlineData(EditorTheme.System, false, PaletteTheme.Light)]
    public void ThemePreferenceResolvesAgainstTheSystemTheme(EditorTheme theme, bool systemDark, PaletteTheme expected)
    {
        var settings = new EditorSettings
        {
            Theme = theme,
        };

        Assert.Equal(expected, settings.ResolvePaletteTheme(systemDark));
    }

    [Fact]
    public void ToolsHaveTheDesignShortcuts()
    {
        var shortcuts = string.Concat(EditorTools.All.Select(info => info.ShortcutKey));

        Assert.Equal("VHSWRUODXPCT", shortcuts);
        Assert.Equal(EditorTool.Diamond, EditorTools.FromShortcut('d'));
        Assert.Null(EditorTools.FromShortcut('M'));
        Assert.Equal("Parallelogram", EditorTools.Get(EditorTool.Parallelogram).DisplayName);
        Assert.Equal("Diamond", EditorTools.Get(EditorTool.Diamond).DisplayName);
        Assert.Equal(DiagramNodeKind.Cylinder, EditorTools.Get(EditorTool.Cylinder).NodeKind);
        Assert.Null(EditorTools.Get(EditorTool.Wire).NodeKind);
        Assert.Equal(EditorTool.Section, EditorTools.ForNodeKind(DiagramNodeKind.Section));
    }

    [Fact]
    public void NodeKindsCarryDisplayNamesAndDefaultSizes()
    {
        var section = DiagramNodeKinds.Get(DiagramNodeKind.Section);
        var cylinder = DiagramNodeKinds.Get(DiagramNodeKind.Cylinder);

        Assert.Equal((480d, 320d), (section.DefaultWidth, section.DefaultHeight));
        Assert.Equal(("Cylinder", 120d, 110d), (cylinder.DisplayName, cylinder.DefaultWidth, cylinder.DefaultHeight));
        Assert.Equal(
            ["Rectangle", "Rounded rectangle", "Ellipse", "Diamond", "Hexagon", "Parallelogram", "Cylinder", "Text"],
            DiagramNodeKinds.Shapes.Select(kind => DiagramNodeKinds.Get(kind).DisplayName));
        Assert.DoesNotContain(DiagramNodeKind.Section, DiagramNodeKinds.Shapes);
        Assert.Equal(8, DiagramNodeKinds.Shapes.Count);
    }

    [Fact]
    public void CanvasViewStateSharesZoomCursorAndToolAndRaisesZoomRequests()
    {
        var view = new CanvasViewState();
        var properties = new List<string?>();
        var requests = new List<(CanvasZoomRequestKind Kind, double Value)>();
        ((INotifyPropertyChanged)view).PropertyChanged += (_, args) => properties.Add(args.PropertyName);
        view.ZoomRequested += (_, args) => requests.Add((args.Kind, args.Value));

        view.Zoom = 1.25;
        view.CursorWorldPosition = new GeoPoint(3, 4);
        view.ActiveTool = EditorTool.Wire;
        view.RequestZoomIn();
        view.RequestFitSelection();
        view.RequestZoomTo(9);

        Assert.Equal([nameof(CanvasViewState.Zoom), nameof(CanvasViewState.CursorWorldPosition), nameof(CanvasViewState.ActiveTool)], properties);
        Assert.Equal(CanvasZoomRequestKind.In, requests[0].Kind);
        Assert.Equal(CanvasZoomRequestKind.FitSelection, requests[1].Kind);
        Assert.Equal((CanvasZoomRequestKind.SetValue, CameraMath.MaxZoom), requests[2]);
        Assert.Throws<ArgumentOutOfRangeException>(() => view.RequestZoomTo(0));
    }
}
