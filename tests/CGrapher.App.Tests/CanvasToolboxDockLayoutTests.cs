using CGrapher.App.Canvas;
using CGrapher.Core.Geometry;

namespace CGrapher.App.Tests;

public sealed class CanvasToolboxDockLayoutTests
{
    // Roughly the app's toolbox, and its minimap and overlay gap from the app theme.
    private const double ToolboxWidth = 500;
    private const double ToolboxHeight = 46;
    private const double MinimapWidth = 208;
    private const double MinimapHeight = 136;
    private const double Spacing = 12;
    private const double DockHeight = 600;
    private const double WideDockWidth = 1250;
    private const double TightDockWidth = 900;

    // The narrowest dock that still fits the toolbox beside the minimap.
    private const double BesideMinWidth = ToolboxWidth + Spacing + MinimapWidth;

    [Fact]
    public void AWideDockCentresTheToolboxAndKeepsTheMinimapInTheCorner()
    {
        var (toolbox, minimap) = Arrange(WideDockWidth);

        Assert.Equal(new GeoPoint((WideDockWidth - ToolboxWidth) / 2, DockHeight - ToolboxHeight), toolbox);
        Assert.Equal(new GeoPoint(WideDockWidth - MinimapWidth, DockHeight - MinimapHeight), minimap);
    }

    [Fact]
    public void ATightDockSlidesTheToolboxLeftUntilItClearsTheMinimap()
    {
        var (toolbox, minimap) = Arrange(TightDockWidth);

        Assert.True(toolbox.X < (TightDockWidth - ToolboxWidth) / 2);
        Assert.Equal(minimap.X - Spacing, toolbox.X + ToolboxWidth);
        Assert.Equal(DockHeight - MinimapHeight, minimap.Y);
    }

    [Fact]
    public void TheToolboxSlidesAllTheWayToTheLeftEdgeBeforeTheMinimapMoves()
    {
        var (toolbox, minimap) = Arrange(BesideMinWidth);

        Assert.Equal(0, toolbox.X);
        Assert.Equal(DockHeight - MinimapHeight, minimap.Y);
    }

    [Fact]
    public void ANarrowDockCentresTheToolboxAndStacksTheMinimapAboveIt()
    {
        var (toolbox, minimap) = Arrange(BesideMinWidth - 1);

        Assert.Equal((BesideMinWidth - 1 - ToolboxWidth) / 2, toolbox.X);
        Assert.Equal(DockHeight - ToolboxHeight, toolbox.Y);
        Assert.Equal(BesideMinWidth - 1 - MinimapWidth, minimap.X);
        Assert.Equal(toolbox.Y - Spacing - MinimapHeight, minimap.Y);
    }

    private static (GeoPoint Toolbox, GeoPoint Minimap) Arrange(double dockWidth) =>
        CanvasToolboxDockLayout.Arrange((dockWidth, DockHeight), (ToolboxWidth, ToolboxHeight), (MinimapWidth, MinimapHeight), Spacing);
}
