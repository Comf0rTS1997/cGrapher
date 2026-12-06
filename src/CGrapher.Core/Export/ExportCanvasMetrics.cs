namespace CGrapher.Core.Export;

/// <summary>Canvas drawing metrics the export reproduces; each mirrors a constant of the app's canvas renderer so exports look like the canvas.</summary>
public static class ExportCanvasMetrics
{
    // Mirrors CanvasTextStyles.FontFamily.
    public const string FontFamily = "Segoe UI Variable Text";

    // Mirrors CanvasTextStyles.ShapeFontSize.
    public const double ShapeFontSize = 14;

    // Mirrors CanvasTextStyles.TextNodeFontSize.
    public const double TextNodeFontSize = 16;

    // Mirrors CanvasTextStyles.ChipFontSize, used by wire label and section title chips.
    public const double ChipFontSize = 12;

    // Mirrors CanvasTextStyles.WireChipPaddingX.
    public const double WireChipPaddingX = 6;

    // Mirrors CanvasTextStyles.WireChipHeight.
    public const double WireChipHeight = 18;

    // Mirrors CanvasTextStyles.SectionChipPaddingX.
    public const double SectionChipPaddingX = 8;

    // Mirrors CanvasTextStyles.SectionChipHeight, a screen size that equals world units at the export zoom.
    public const double SectionChipHeight = 22;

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
