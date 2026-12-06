using CGrapher.Core.Geometry;

namespace CGrapher.Core.Camera;

/// <summary>Camera limits, durations and pure zoom/grid helpers from the approved design.</summary>
public static class CameraMath
{
    public const double MinZoom = .1;
    public const double MaxZoom = 4;

    /// <summary>Zoom factor of one zoom-in or zoom-out step.</summary>
    public const double ZoomStepFactor = 1.25;

    /// <summary>Screen padding kept around content when fitting.</summary>
    public const double FitPadding = 96;

    /// <summary>Fitting never zooms in further than this.</summary>
    public const double FitMaxZoom = 1.5;

    public const double FitDurationMs = 360;
    public const double ResetZoomDurationMs = 280;
    public const double NewDocumentDurationMs = 300;
    public const double MinimapJumpDurationMs = 220;

    /// <summary>World spacing of the canvas dot grid at 100 %.</summary>
    public const double DotGridSpacing = 20;

    /// <summary>Wheel delta in pixels per line when the wheel reports lines.</summary>
    public const double WheelLineHeight = 16;

    /// <summary>Full range of the logarithmic zoom slider.</summary>
    public const double SliderRange = 1000;

    private const double MinDotSpacingPixels = 12;
    private const double MaxDotSpacingPixels = 64;
    private const double DotSpacingGrowth = 5;
    private const double DotSpacingShrink = 2;
    private const double WheelFineDeltaLimit = 40;
    private const double WheelFineRate = .01;
    private const double WheelCoarseRate = .0025;

    public static double ClampZoom(double zoom) => Math.Clamp(zoom, MinZoom, MaxZoom);

    /// <summary>Zoom that fits the bounds inside the padded viewport, clamped to [MinZoom, FitMaxZoom].</summary>
    public static double FitZoom(GeoRect bounds, double viewportWidth, double viewportHeight)
    {
        var zoom = Math.Min((viewportWidth - (FitPadding * 2)) / bounds.Width, (viewportHeight - (FitPadding * 2)) / bounds.Height);
        return Math.Clamp(zoom, MinZoom, FitMaxZoom);
    }

    /// <summary>Zoom factor for a pixel wheel delta; small deltas (touchpads) zoom faster per pixel.</summary>
    public static double WheelZoomFactor(double deltaY)
    {
        var rate = Math.Abs(deltaY) < WheelFineDeltaLimit ? WheelFineRate : WheelCoarseRate;
        return Math.Exp(-deltaY * rate);
    }

    /// <summary>On-screen dot spacing that stays readable at every zoom.</summary>
    public static double DotSpacing(double zoom)
    {
        var spacing = DotGridSpacing * zoom;
        while (spacing < MinDotSpacingPixels)
        {
            spacing *= DotSpacingGrowth;
        }

        return spacing >= MaxDotSpacingPixels ? spacing / DotSpacingShrink : spacing;
    }

    /// <summary>Maps zoom onto the logarithmic slider range [0, SliderRange].</summary>
    public static double ZoomToSlider(double zoom) => Math.Log(zoom / MinZoom) / Math.Log(MaxZoom / MinZoom) * SliderRange;

    public static double SliderToZoom(double sliderValue) => MinZoom * Math.Exp(sliderValue / SliderRange * Math.Log(MaxZoom / MinZoom));
}
