using CGrapher.Core.Export;
using static CGrapher.Core.Tests.TestDiagrams;

namespace CGrapher.Core.Tests.Export;

public sealed class ExportSizingTests
{
    private const int PointPrecision = 2;
    private const double A4ShortPoints = 595.28;
    private const double A4LongPoints = 841.89;

    [Fact]
    public void ScaleMultipliesTheSceneSize()
    {
        var size = ExportSizing.Raster(new ExportRasterOptions { Scale = 2 }, 300, 200);

        Assert.Equal(new ExportRasterSize(600, 400, 2, 192), size);
        Assert.False(size.IsTooLarge);
    }

    [Fact]
    public void DpiScalesFromNinetySixDpi()
    {
        var size = ExportSizing.Raster(new ExportRasterOptions { Sizing = ExportRasterSizing.Dpi, Dpi = 300 }, 96, 48);

        Assert.Equal(new ExportRasterSize(300, 150, 3.125, 300), size);
    }

    [Fact]
    public void FractionalPixelsRoundUpButFloatingPointNoiseDoesNot()
    {
        Assert.Equal(152, ExportSizing.Raster(new ExportRasterOptions { Scale = 1.5 }, 101, 10).PixelWidth);
        Assert.Equal(30, ExportSizing.Raster(new ExportRasterOptions { Scale = .1 * 3 }, 100, 10).PixelWidth);
    }

    [Fact]
    public void HugeOutputsAreFlaggedTooLarge()
    {
        Assert.False(ExportSizing.Raster(new ExportRasterOptions { Scale = 2 }, 8192, 100).IsTooLarge);
        Assert.True(ExportSizing.Raster(new ExportRasterOptions { Scale = 2 }, 8193, 100).IsTooLarge);
        Assert.True(ExportSizing.Raster(new ExportRasterOptions { Scale = 1 }, 12000, 12000).IsTooLarge);
    }

    [Fact]
    public void PaddingGrowsTheSceneOnEverySide()
    {
        var document = ExportTestScenes.Sample();
        var options = ExportTestScenes.LightOptions(ExportFormat.Png);

        var tight = ExportTestScenes.Build(document, ExportTestScenes.WithCommon(options, common => common with { Padding = 0 }));
        var padded = ExportTestScenes.Build(document, ExportTestScenes.WithCommon(options, common => common with { Padding = 50 }));

        Assert.Equal(tight.Width + 100, padded.Width);
        Assert.Equal(tight.Height + 100, padded.Height);
        Assert.Equal(padded.Area, tight.AreaWithPadding(50));
        var estimate = ExportSizing.Estimate(options, padded);
        Assert.Equal(padded.Width * 2, estimate.Width);
        Assert.Equal(ExportSizeUnit.Pixels, estimate.Unit);
    }

    [Fact]
    public void AutoOrientationTurnsWideDiagramsLandscape()
    {
        var wide = ExportSizing.Pdf(new ExportPdfOptions { PageSize = ExportPdfPageSize.A4 }, 800, 400);
        var tall = ExportSizing.Pdf(new ExportPdfOptions { PageSize = ExportPdfPageSize.A4 }, 400, 800);

        Assert.True(wide.IsLandscape);
        Assert.Equal(A4LongPoints, wide.PageWidth, PointPrecision);
        Assert.Equal(A4ShortPoints, wide.PageHeight, PointPrecision);
        Assert.False(tall.IsLandscape);
        Assert.Equal(A4ShortPoints, tall.PageWidth, PointPrecision);
    }

    [Fact]
    public void FixedOrientationWins()
    {
        var page = ExportSizing.Pdf(new ExportPdfOptions { PageSize = ExportPdfPageSize.A4, Orientation = ExportPdfOrientation.Portrait }, 800, 400);

        Assert.False(page.IsLandscape);
        Assert.Equal(A4ShortPoints, page.PageWidth, PointPrecision);
        Assert.Equal(A4LongPoints, page.PageHeight, PointPrecision);
    }

    [Theory]
    [InlineData(ExportPdfPageSize.A3, 841.89, 1190.55)]
    [InlineData(ExportPdfPageSize.Letter, 612, 792)]
    [InlineData(ExportPdfPageSize.Legal, 612, 1008)]
    public void PageSizesAreTheStandardPointSizes(ExportPdfPageSize pageSize, double width, double height)
    {
        var page = ExportSizing.Pdf(new ExportPdfOptions { PageSize = pageSize, Orientation = ExportPdfOrientation.Portrait }, 100, 100);

        Assert.Equal(width, page.PageWidth, PointPrecision);
        Assert.Equal(height, page.PageHeight, PointPrecision);
    }

    [Fact]
    public void FitToPageFillsThePrintableAreaAndCentresTheDiagram()
    {
        var page = ExportSizing.Pdf(new ExportPdfOptions { PageSize = ExportPdfPageSize.A4, MarginMm = 10 }, 800, 400);
        var margin = ExportUnits.MillimetresToPoints(10);

        var expectedScale = Math.Min((A4LongPoints - (2 * margin)) / 800, (A4ShortPoints - (2 * margin)) / 400);
        Assert.Equal(expectedScale, page.Scale, PointPrecision);
        Assert.Equal(page.PageWidth / 2, page.ContentRect.Center.X, PointPrecision);
        Assert.Equal(page.PageHeight / 2, page.ContentRect.Center.Y, PointPrecision);
        Assert.Equal(margin, page.ContentRect.X, PointPrecision);
        Assert.False(page.IsClipped);
    }

    [Fact]
    public void ActualSizeUsesThreeQuarterPointsPerUnitAndFlagsClipping()
    {
        var small = ExportSizing.Pdf(new ExportPdfOptions { PageSize = ExportPdfPageSize.A4, FitToPage = false }, 400, 300);
        var large = ExportSizing.Pdf(new ExportPdfOptions { PageSize = ExportPdfPageSize.A4, FitToPage = false }, 2000, 300);

        Assert.Equal(.75, small.Scale);
        Assert.Equal(300, small.ContentRect.Width, PointPrecision);
        Assert.False(small.IsClipped);
        Assert.True(large.IsClipped);
    }

    [Fact]
    public void FitToDiagramSizesThePageToTheDiagramPlusMargins()
    {
        var page = ExportSizing.Pdf(new ExportPdfOptions { MarginMm = 10 }, 400, 300);
        var margin = ExportUnits.MillimetresToPoints(10);

        Assert.Equal(.75, page.Scale);
        Assert.Equal(300 + (2 * margin), page.PageWidth, PointPrecision);
        Assert.Equal(225 + (2 * margin), page.PageHeight, PointPrecision);
        AssertRect(margin, margin, 300, 225, page.ContentRect);
    }

    [Fact]
    public void FitToDiagramShrinksDiagramsBeyondTheLargestPage()
    {
        var page = ExportSizing.Pdf(new ExportPdfOptions(), 40000, 1000);

        Assert.Equal(ExportSizing.MaxPdfPageSide, page.PageWidth, PointPrecision);
        Assert.True(page.Scale < ExportUnits.PointsPerDip);
    }

    [Fact]
    public void EstimateUsesTheUnitOfTheFormat()
    {
        var svg = ExportSizing.Estimate(ExportOptions.DefaultFor(ExportFormat.Svg), 321, 123);
        var pdf = ExportSizing.Estimate(ExportOptions.DefaultFor(ExportFormat.Pdf), 400, 300);
        var jpeg = ExportSizing.Estimate(ExportOptions.DefaultFor(ExportFormat.Jpeg), 400, 300);

        Assert.Equal(new ExportSizeEstimate(321, 123, ExportSizeUnit.Pixels, false, false), svg);
        Assert.Equal(ExportSizeUnit.Points, pdf.Unit);
        Assert.Equal(new ExportSizeEstimate(800, 600, ExportSizeUnit.Pixels, false, false), jpeg);
    }

    [Theory]
    [InlineData(0, 10)]
    [InlineData(10, -1)]
    [InlineData(double.NaN, 10)]
    public void NonPositiveSizesAreRejected(double width, double height) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => ExportSizing.Raster(new ExportRasterOptions(), width, height));
}
