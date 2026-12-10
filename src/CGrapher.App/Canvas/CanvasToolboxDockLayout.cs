using CGrapher.Core.Geometry;

namespace CGrapher.App.Canvas;

/// <summary>Places the toolbox centred along the bottom of the dock and keeps it clear of the minimap in the bottom-right corner.</summary>
public static class CanvasToolboxDockLayout
{
    private const double LeftEdge = 0;
    private const double Half = 2;

    /// <summary>Returns the top-left corners of the toolbox and the minimap inside a dock of the given size.</summary>
    public static (GeoPoint Toolbox, GeoPoint Minimap) Arrange(
        (double Width, double Height) dock,
        (double Width, double Height) toolbox,
        (double Width, double Height) minimap,
        double spacing)
    {
        var minimapLeft = dock.Width - minimap.Width;
        var centredLeft = (dock.Width - toolbox.Width) / Half;

        // Slide left of centre to clear the minimap; when even the left edge is too close, the minimap stacks above instead.
        var besideLeft = Math.Min(centredLeft, minimapLeft - spacing - toolbox.Width);
        var fitsBeside = besideLeft >= LeftEdge;
        var toolboxLeft = fitsBeside ? besideLeft : Math.Max(LeftEdge, centredLeft);
        var toolboxTop = dock.Height - toolbox.Height;
        var minimapBottom = fitsBeside ? dock.Height : toolboxTop - spacing;
        return (new GeoPoint(toolboxLeft, toolboxTop), new GeoPoint(minimapLeft, minimapBottom - minimap.Height));
    }
}
