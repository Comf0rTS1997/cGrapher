using CGrapher.Core.Camera;
using CGrapher.Core.Export;
using CGrapher.Core.Geometry;
using CGrapher.Core.Model;
using Role = CGrapher.Core.Export.ExportPrimitiveRole;
using static CGrapher.Core.Tests.Export.ExportTestScenes;
using static CGrapher.Core.Tests.TestDiagrams;

namespace CGrapher.Core.Tests.Export;

/// <summary>Dot grids stream their dots, skip dots below a pixel and are left out past the dot limit.</summary>
public sealed class ExportDotGridTests
{
    // A 100k x 60k export, the size whose 15 million dots the reviewer saw materialised.
    private const double HugeWidth = 100000;
    private const double HugeHeight = 60000;
    private const double ActualSize = 1;
    private const double TinyPreviewScale = .1;

    // Room for the enumerator and nothing per dot.
    private const long FewBytes = 1024;

    private static readonly double spacing = CameraMath.DotSpacing(ExportCanvasMetrics.Zoom);

    [Fact]
    public void HugeGridsHandOutTheirDotsWithoutStoringThem()
    {
        var grid = Grid(new GeoRect(0, 0, HugeWidth, HugeHeight), default, ActualSize);
        var before = GC.GetAllocatedBytesForCurrentThread();

        var minor = grid.MinorCenters();
        var count = 0L;
        var last = default(GeoPoint);
        foreach (var center in minor)
        {
            count++;
            last = center;
        }

        Assert.True(GC.GetAllocatedBytesForCurrentThread() - before < FewBytes);
        Assert.Equal(((HugeWidth / spacing) + 1) * ((HugeHeight / spacing) + 1), count);
        Assert.Equal(minor.LongCount, count);
        Assert.Equal(new GeoPoint(HugeWidth, HugeHeight), last);
        Assert.Equal(last, minor[minor.Count - 1]);
        Assert.True(grid.WorstCaseDotCount > ExportDotGridPrimitive.DotLimit);
    }

    [Fact]
    public void LatticesHoldTheSameDotsAsAPlainScan()
    {
        var grid = Grid(new GeoRect(3.5, -7.25, 437, 211), new GeoPoint(-11, 4), ActualSize);

        Assert.Equal(Scan(grid, grid.Spacing, grid.MinorRadius), grid.MinorCenters());
        Assert.Equal(Scan(grid, grid.Spacing * grid.DotsPerMajor, grid.MajorRadius), grid.MajorCenters());
        Assert.True(grid.WorstCaseDotCount >= grid.MinorCenters().Count + grid.MajorCenters().Count);
        Assert.Throws<ArgumentOutOfRangeException>(() => grid.MinorCenters()[grid.MinorCenters().Count]);
    }

    [Theory]
    [InlineData(.25, false, false)]
    [InlineData(.34, false, true)]
    [InlineData(.4, true, true)]
    [InlineData(2, true, true)]
    public void DotsNarrowerThanAnOutputPixelAreSkipped(double outputScale, bool minorShown, bool majorShown)
    {
        var grid = Grid(new GeoRect(0, 0, 400, 300), default, outputScale);

        Assert.Equal(minorShown, grid.MinorCenters().Count > 0);
        Assert.Equal(majorShown, grid.MajorCenters().Count > 0);
        Assert.Equal(minorShown, Grid(new GeoRect(0, 0, 400, 300), default, TinyPreviewScale).MinorCenters(outputScale).Count > 0);
        Assert.Empty(grid.MinorCenters(TinyPreviewScale));
    }

    [Fact]
    public void ActualSizePdfPagesOfHugeDiagramsLeaveTheGridOutAndTheEstimateSaysSo()
    {
        var document = Document([Rect("a", 0, 0, 100, 50), Rect("b", HugeWidth, HugeHeight, 100, 50)]);
        var pdf = Dotted(LightOptions(ExportFormat.Pdf) with { Pdf = new ExportPdfOptions { PageSize = ExportPdfPageSize.A4, FitToPage = false } });
        var svg = Dotted(LightOptions(ExportFormat.Svg));

        var pdfScene = Build(document, pdf);
        var svgScene = Build(document, svg);

        Assert.Empty(WithRole(pdfScene, Role.DotGrid));
        var estimate = ExportSizing.Estimate(pdf, pdfScene);
        var warning = Assert.IsType<ExportProblemDotGridOmitted>(Assert.Single(estimate.Warnings));
        Assert.True(estimate.OmitsDots);
        Assert.False(warning.Blocks);
        Assert.Equal(ExportDotGridPrimitive.DotLimit, warning.Limit);
        Assert.True(warning.DotCount > warning.Limit);
        Assert.Equal([warning], ExportSizing.FindWarnings(pdf, pdfScene.Width, pdfScene.Height));
        Assert.Single(WithRole(svgScene, Role.DotGrid));
        Assert.False(ExportSizing.Estimate(svg, svgScene).OmitsDots);
    }

    [Fact]
    public void FittedPdfPagesOfHugeDiagramsKeepAGridWhoseDotsAreTooSmallToDraw()
    {
        var document = Document([Rect("a", 0, 0, 100, 50), Rect("b", HugeWidth, HugeHeight, 100, 50)]);
        var pdf = Dotted(LightOptions(ExportFormat.Pdf));

        var scene = Build(document, pdf);

        var grid = Assert.IsType<ExportDotGridPrimitive>(Assert.Single(WithRole(scene, Role.DotGrid)));
        Assert.Equal(ExportSizing.Pdf(pdf.Pdf, scene.Width, scene.Height).Scale, grid.OutputScale);
        Assert.Empty(grid.MinorCenters());
        Assert.Empty(grid.MajorCenters());
        Assert.False(ExportSizing.Estimate(pdf, scene).OmitsDots);
    }

    [Fact]
    public void OrdinaryExportsKeepTheirDotsAtTheRasterScale()
    {
        var png = Dotted(LightOptions(ExportFormat.Png));

        var scene = Build(Sample(), png);

        var grid = Assert.IsType<ExportDotGridPrimitive>(Assert.Single(WithRole(scene, Role.DotGrid)));
        Assert.Equal(png.Raster.EffectiveScale, grid.OutputScale);
        Assert.NotEmpty(grid.MinorCenters());
        Assert.False(ExportSizing.Estimate(png, scene).OmitsDots);
        Assert.False(ExportSizing.OmitsDots(LightOptions(ExportFormat.Png), HugeWidth, HugeHeight));
    }

    private static ExportOptions Dotted(ExportOptions options) => WithCommon(options, common => common with { IncludeDots = true });

    private static ExportDotGridPrimitive Grid(GeoRect area, GeoPoint origin, double outputScale) => new(
        area,
        origin,
        spacing,
        ExportCanvasMetrics.DotsPerMajor,
        ExportCanvasMetrics.MinorDotRadius,
        ExportColor.White,
        ExportCanvasMetrics.MajorDotRadius,
        ExportColor.White,
        outputScale);

    // The dots a grid had before it streamed them: every lattice point whose dot reaches into the area, row by row.
    private static List<GeoPoint> Scan(ExportDotGridPrimitive grid, double step, double radius)
    {
        var reach = grid.Area.Inflate(radius);
        var centers = new List<GeoPoint>();
        for (var row = Math.Ceiling((reach.Y - grid.MajorOrigin.Y) / step); row <= Math.Floor((reach.Bottom - grid.MajorOrigin.Y) / step); row++)
        {
            for (var column = Math.Ceiling((reach.X - grid.MajorOrigin.X) / step); column <= Math.Floor((reach.Right - grid.MajorOrigin.X) / step); column++)
            {
                centers.Add(new GeoPoint(grid.MajorOrigin.X + (column * step), grid.MajorOrigin.Y + (row * step)));
            }
        }

        return centers;
    }
}
