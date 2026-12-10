using CGrapher.Core.Model;

namespace CGrapher.App.Canvas;

/// <summary>When the canvas switches from full detail to the cached overview drawing.</summary>
internal static class CanvasLevelOfDetail
{
    /// <summary>Shape labels smaller than this on screen are unreadable, so below it the canvas draws the overview without text, arrowheads or images.</summary>
    public const double MinLegibleFontPixels = 7;

    /// <summary>Highest overview zoom at the design shape label size (50 %); recorded overview outlines are sized for it, so they never depend on the settings.</summary>
    public const double DesignOverviewMaxZoom = MinLegibleFontPixels / DiagramTextMetrics.DefaultFontSize;

    /// <summary>Highest zoom that still draws the overview: below it, shape labels at the default size are smaller than the legible size.</summary>
    public static double OverviewMaxZoom(DiagramTextMetrics metrics) => MinLegibleFontPixels / metrics.DefaultSize;

    public static bool IsOverview(double zoom, DiagramTextMetrics metrics) => zoom < OverviewMaxZoom(metrics);
}
