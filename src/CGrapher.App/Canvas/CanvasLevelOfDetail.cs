namespace CGrapher.App.Canvas;

/// <summary>When the canvas switches from full detail to the cached overview drawing.</summary>
internal static class CanvasLevelOfDetail
{
    /// <summary>Shape labels smaller than this on screen are unreadable, so below it (50 % zoom) the canvas draws the overview without text, arrowheads or images.</summary>
    public const double MinLegibleFontPixels = 7;

    /// <summary>Highest zoom that still draws the overview.</summary>
    public const double OverviewMaxZoom = MinLegibleFontPixels / CanvasTextStyles.ShapeFontSize;

    public static bool IsOverview(double zoom) => zoom < OverviewMaxZoom;
}
