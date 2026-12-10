namespace CGrapher.Core.Export;

/// <summary>Canvas drawing metrics the export reproduces; each mirrors a constant of the app's canvas renderer so exports look like the canvas, while label fonts come from DiagramTextMetrics.</summary>
public static class ExportCanvasMetrics
{
    // Mirrors CanvasTextStyles.ChipCornerRadius.
    public const double ChipCornerRadius = 4;

    // Mirrors CanvasTextStyles.UntitledSection.
    public const string UntitledSection = "Section";

    // Mirrors CanvasRendererTitles.TitleRingWidth.
    public const double TitleRingWidth = 1;

    // Mirrors CanvasRendererTitles.TitleRingOpacity.
    public const double TitleRingOpacity = .35;

    // Mirrors CanvasRendererSections.SectionStrokeWidth.
    public const double SectionStrokeWidth = 1;

    // Mirrors CanvasRendererWires.ArrowOutlineWidth.
    public const double ArrowOutlineWidth = 1;

    // Mirrors CanvasRendererShapes.MissingImageStrokeWidth.
    public const double MissingImageStrokeWidth = 1;

    // Mirrors the dash of CanvasStrokeStyles.RoundDashed, in stroke widths.
    public const double WireDashWidths = 3;

    // Mirrors the gap of CanvasStrokeStyles.RoundDashed, in stroke widths.
    public const double WireGapWidths = 2.5;

    // Mirrors CanvasDotGrid.MinorDotRadius.
    public const double MinorDotRadius = 1.25;

    // Mirrors CanvasDotGrid.MajorDotRadius.
    public const double MajorDotRadius = 1.5;

    // Mirrors CanvasDotGrid.DotsPerMajor.
    public const int DotsPerMajor = 5;

    /// <summary>Canvas zoom an export reproduces: one world unit per output pixel at 1×.</summary>
    public const double Zoom = 1;
}
