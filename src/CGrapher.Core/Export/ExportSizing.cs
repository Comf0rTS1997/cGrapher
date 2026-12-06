using CGrapher.Core.Geometry;

namespace CGrapher.Core.Export;

/// <summary>Pure output-size maths for the export dialog's estimate and for the writers.</summary>
public static class ExportSizing
{
    /// <summary>Longest PDF page side; viewers reject pages over 200 inches, so fit-to-diagram pages shrink the diagram instead.</summary>
    public const double MaxPdfPageSide = 14400;

    // Absorbs floating-point noise so 100.0000001 pixels round to 100, not 101.
    private const double PixelTolerance = 1e-6;
    private const double Half = .5;

    // SVG user units are world units; viewers scale the drawing themselves.
    private const double SvgUnitsPerWorldUnit = 1;

    // Portrait page sizes in millimetres, indexed by ExportPdfPageSize; FitToDiagram has none.
    private static readonly (double Width, double Height)[] pageSizesMm =
    [
        (0, 0),
        (210, 297),
        (297, 420),
        (215.9, 279.4),
        (215.9, 355.6),
    ];

    /// <summary>Pixel size of a scene of the given world size (padding included) at the raster options' scale or DPI.</summary>
    public static ExportRasterSize Raster(ExportRasterOptions raster, double width, double height)
    {
        ArgumentNullException.ThrowIfNull(raster);
        RequirePositive(width, height);
        var scale = raster.EffectiveScale;
        return new ExportRasterSize(ToPixels(width * scale), ToPixels(height * scale), scale, raster.EffectiveDpi);
    }

    /// <summary>Page size and diagram placement of a scene of the given world size (padding included).</summary>
    public static ExportPdfPageLayout Pdf(ExportPdfOptions pdf, double width, double height)
    {
        ArgumentNullException.ThrowIfNull(pdf);
        RequirePositive(width, height);
        var margin = ExportUnits.MillimetresToPoints(pdf.MarginMm);
        return pdf.PageSize == ExportPdfPageSize.FitToDiagram ? FitToDiagram(width, height, margin) : FixedPage(pdf, width, height, margin);
    }

    /// <summary>Portrait size of a fixed page in millimetres.</summary>
    public static (double Width, double Height) PageSizeMm(ExportPdfPageSize pageSize)
    {
        if (!Enum.IsDefined(pageSize) || pageSize == ExportPdfPageSize.FitToDiagram)
        {
            throw new ArgumentOutOfRangeException(nameof(pageSize), pageSize, "Only fixed page sizes have a size of their own.");
        }

        return pageSizesMm[(int)pageSize];
    }

    /// <summary>Output size of a scene of the given world size (padding included) for the chosen format.</summary>
    public static ExportSizeEstimate Estimate(ExportOptions options, double width, double height)
    {
        ArgumentNullException.ThrowIfNull(options);
        var format = options.FormatInfo;
        if (format.IsRaster)
        {
            var size = Raster(options.Raster, width, height);
            return new ExportSizeEstimate(size.PixelWidth, size.PixelHeight, ExportSizeUnit.Pixels, size.IsTooLarge, false) { Warnings = FindWarnings(options, width, height) };
        }

        if (format.Format == ExportFormat.Svg)
        {
            RequirePositive(width, height);
            return new ExportSizeEstimate(width, height, ExportSizeUnit.Pixels, false, false);
        }

        var page = Pdf(options.Pdf, width, height);
        return new ExportSizeEstimate(page.PageWidth, page.PageHeight, ExportSizeUnit.Points, false, page.IsClipped) { Warnings = FindWarnings(options, width, height) };
    }

    /// <summary>Output pixels (points for PDF, user units for SVG) per world unit an export of the given world size is drawn at.</summary>
    public static double OutputScale(ExportOptions options, double width, double height)
    {
        ArgumentNullException.ThrowIfNull(options);
        var format = options.FormatInfo;
        if (format.IsRaster)
        {
            return options.Raster.EffectiveScale;
        }

        return format.Format == ExportFormat.Svg ? SvgUnitsPerWorldUnit : Pdf(options.Pdf, width, height).Scale;
    }

    /// <summary>True when the export leaves its dot grid out because drawing it dot by dot would pass <see cref="ExportDotGridPrimitive.DotLimit"/>.</summary>
    public static bool OmitsDots(ExportOptions options, double width, double height) => DotGridProblem(options, width, height) is not null;

    /// <summary>Problems an export of the given world size works around without blocking, such as a dot grid left out.</summary>
    public static IReadOnlyList<ExportProblem> FindWarnings(ExportOptions options, double width, double height) =>
        DotGridProblem(options, width, height) is { } problem ? [problem] : [];

    /// <summary>Output size of a built scene for the chosen format.</summary>
    public static ExportSizeEstimate Estimate(ExportOptions options, ExportScene scene)
    {
        ArgumentNullException.ThrowIfNull(scene);
        return Estimate(options, scene.Width, scene.Height);
    }

    private static ExportProblemDotGridOmitted? DotGridProblem(ExportOptions options, double width, double height)
    {
        ArgumentNullException.ThrowIfNull(options);

        // SVG repeats one pattern tile, so its size does not grow with the number of dots.
        if (!options.Common.IncludeDots || options.Format == ExportFormat.Svg)
        {
            return null;
        }

        var grid = ExportSceneBuilder.CanvasDotGrid(new GeoRect(0, 0, width, height), default, ExportSceneColors.Light, OutputScale(options, width, height));
        var dots = grid.WorstCaseDotCount;
        return dots > ExportDotGridPrimitive.DotLimit ? new ExportProblemDotGridOmitted(dots, ExportDotGridPrimitive.DotLimit) : null;
    }

    private static ExportPdfPageLayout FitToDiagram(double width, double height, double margin)
    {
        var room = MaxPdfPageSide - (2 * margin);
        var scale = Math.Min(ExportUnits.PointsPerDip, Math.Min(room / width, room / height));
        var content = new GeoRect(margin, margin, width * scale, height * scale);
        return new ExportPdfPageLayout(content.Width + (2 * margin), content.Height + (2 * margin), width > height, scale, content, false);
    }

    private static ExportPdfPageLayout FixedPage(ExportPdfOptions pdf, double width, double height, double margin)
    {
        var (shortSide, longSide) = PageSizeMm(pdf.PageSize);
        var landscape = pdf.Orientation switch
        {
            ExportPdfOrientation.Landscape => true,
            ExportPdfOrientation.Portrait => false,
            _ => width > height,
        };
        var pageWidth = ExportUnits.MillimetresToPoints(landscape ? longSide : shortSide);
        var pageHeight = ExportUnits.MillimetresToPoints(landscape ? shortSide : longSide);
        var printableWidth = pageWidth - (2 * margin);
        var printableHeight = pageHeight - (2 * margin);
        var scale = pdf.FitToPage ? Math.Min(printableWidth / width, printableHeight / height) : ExportUnits.PointsPerDip;
        var contentWidth = width * scale;
        var contentHeight = height * scale;
        var content = new GeoRect(margin + ((printableWidth - contentWidth) * Half), margin + ((printableHeight - contentHeight) * Half), contentWidth, contentHeight);
        var clipped = contentWidth > printableWidth + PixelTolerance || contentHeight > printableHeight + PixelTolerance;
        return new ExportPdfPageLayout(pageWidth, pageHeight, landscape, scale, content, clipped);
    }

    private static int ToPixels(double length) => (int)Math.Clamp(Math.Ceiling(length - PixelTolerance), 1, int.MaxValue);

    private static void RequirePositive(double width, double height)
    {
        if (!double.IsFinite(width) || width <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(width), width, "The export width must be a positive finite number.");
        }

        if (!double.IsFinite(height) || height <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(height), height, "The export height must be a positive finite number.");
        }
    }
}
