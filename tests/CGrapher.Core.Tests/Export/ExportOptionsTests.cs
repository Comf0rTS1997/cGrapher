using CGrapher.Core.Export;
using CGrapher.Core.Palette;

namespace CGrapher.Core.Tests.Export;

public sealed class ExportOptionsTests
{
    public static TheoryData<ExportFormat> AllFormats => new(Enum.GetValues<ExportFormat>());

    [Theory]
    [MemberData(nameof(AllFormats))]
    public void DefaultsAreValidForEveryFormat(ExportFormat format)
    {
        var options = ExportOptions.DefaultFor(format);

        Assert.Equal(format, options.Format);
        Assert.Empty(options.Validate());
        Assert.Equal(ExportScope.WholeDiagram, options.Common.Scope);
        Assert.Equal(ExportCommonOptions.DefaultPadding, options.Common.Padding);
        Assert.False(options.Common.IncludeDots);
    }

    [Fact]
    public void ImageFormatsDefaultToTheCanvasLookAndPdfToLightOnWhite()
    {
        var png = ExportOptions.DefaultFor(ExportFormat.Png);
        var pdf = ExportOptions.DefaultFor(ExportFormat.Pdf);

        Assert.Equal(ExportTheme.FollowApp, png.Common.Theme);
        Assert.Equal(ExportBackgroundKind.Canvas, png.Common.Background.Kind);
        Assert.Equal(ExportRasterSizing.Scale, png.Raster.Sizing);
        Assert.Equal(2, png.Raster.Scale);
        Assert.Equal(90, png.Raster.JpegQuality);
        Assert.Equal(ExportTheme.Light, pdf.Common.Theme);
        Assert.Equal(ExportBackgroundKind.White, pdf.Common.Background.Kind);
        Assert.Equal(ExportPdfPageSize.FitToDiagram, pdf.Pdf.PageSize);
        Assert.Equal(ExportPdfOrientation.Auto, pdf.Pdf.Orientation);
        Assert.Equal(10, pdf.Pdf.MarginMm);
        Assert.True(pdf.Pdf.FitToPage);
        Assert.Null(pdf.Pdf.Title);
        Assert.True(ExportOptions.DefaultFor(ExportFormat.Svg).Svg.EmbedImages);
    }

    [Fact]
    public void FormatsDescribeTheirFilesAndCapabilities()
    {
        Assert.Equal(Enum.GetValues<ExportFormat>(), ExportFormats.All.Select(info => info.Format));
        Assert.Equal(".jpg", ExportFormats.Get(ExportFormat.Jpeg).FileExtension);
        Assert.Equal("image/svg+xml", ExportFormats.Get(ExportFormat.Svg).MimeType);
        Assert.Equal("application/pdf", ExportFormats.Get(ExportFormat.Pdf).MimeType);
        Assert.Equal(
            [ExportFormat.Png, ExportFormat.Tiff, ExportFormat.Gif],
            ExportFormats.All.Where(info => info.IsRaster && info.SupportsTransparency).Select(info => info.Format));
        Assert.True(ExportFormats.Get(ExportFormat.Gif).HasOneBitTransparency);
        Assert.True(ExportFormats.Get(ExportFormat.Jpeg).HasQuality);
        Assert.Equal(ExportFormat.Jpeg, ExportFormats.FromExtension(".JPEG"));
        Assert.Equal(ExportFormat.Tiff, ExportFormats.FromExtension(".tif"));
        Assert.Equal(ExportFormat.Png, ExportFormats.FromExtension(".png"));
        Assert.Null(ExportFormats.FromExtension(".txt"));
    }

    [Fact]
    public void TheFormatListCannotBeChangedFromOutside()
    {
        Assert.False(ExportFormats.All is ExportFormatInfo[] or List<ExportFormatInfo>);
        Assert.Throws<NotSupportedException>(() => ((IList<ExportFormatInfo>)ExportFormats.All)[0] = ExportFormats.Get(ExportFormat.Pdf));
    }

    [Theory]
    [InlineData(ExportFormat.Jpeg)]
    [InlineData(ExportFormat.Bmp)]
    public void OpaqueFormatsRejectATransparentBackground(ExportFormat format)
    {
        var options = Transparent(format);

        var problem = Assert.Single(options.Validate());
        Assert.Contains("cannot have a transparent background", problem, StringComparison.Ordinal);
        var exception = Assert.Throws<ExportException>(options.EnsureValid);
        Assert.Equal(problem, exception.Message);
    }

    [Theory]
    [InlineData(ExportFormat.Png)]
    [InlineData(ExportFormat.Tiff)]
    [InlineData(ExportFormat.Gif)]
    [InlineData(ExportFormat.Svg)]
    [InlineData(ExportFormat.Pdf)]
    public void TransparentCapableFormatsAcceptATransparentBackground(ExportFormat format) => Assert.Empty(Transparent(format).Validate());

    [Fact]
    public void OutOfRangeValuesAreAllReported()
    {
        var jpeg = ExportOptions.DefaultFor(ExportFormat.Jpeg);
        var options = jpeg with
        {
            Common = jpeg.Common with { Padding = 600 },
            Raster = jpeg.Raster with { Scale = 10, JpegQuality = 0 },
        };

        var problems = options.Validate();

        Assert.Equal(3, problems.Count);
        Assert.Contains("Padding must be between 0 and 512 px; it is 600.", problems);
        Assert.Contains(problems, problem => problem.StartsWith("Scale must be between 0.25 and 8", StringComparison.Ordinal));
        Assert.Contains(problems, problem => problem.StartsWith("JPEG quality must be between 1 and 100", StringComparison.Ordinal));
        Assert.Equal(problems, Assert.Throws<ExportException>(options.EnsureValid).Problems);
    }

    [Fact]
    public void OnlyTheSettingsOfTheChosenFormatAreChecked()
    {
        var png = ExportOptions.DefaultFor(ExportFormat.Png);
        var pdf = ExportOptions.DefaultFor(ExportFormat.Pdf);

        Assert.Empty((png with { Raster = png.Raster with { JpegQuality = 0, Dpi = 1 }, Pdf = png.Pdf with { MarginMm = -5 } }).Validate());
        Assert.Single((pdf with { Pdf = pdf.Pdf with { MarginMm = 60 } }).Validate());
        Assert.Single((png with { Raster = png.Raster with { Sizing = ExportRasterSizing.Dpi, Dpi = 20 } }).Validate());
    }

    [Fact]
    public void MissingSubSettingsAreReported()
    {
        var options = ExportOptions.DefaultFor(ExportFormat.Png) with { Common = null! };

        Assert.Equal(["The common export settings are missing."], options.Validate());
    }

    [Fact]
    public void ProblemsCarryTheirKindAndTypedDetails()
    {
        var jpeg = ExportOptions.DefaultFor(ExportFormat.Jpeg);
        var options = jpeg with
        {
            Common = jpeg.Common with { Padding = 600, Theme = (ExportTheme)42, Background = ExportBackground.Of(ExportBackgroundKind.Transparent) },
            Raster = jpeg.Raster with { JpegQuality = 0 },
        };

        var problems = options.FindProblems();

        Assert.Equal(
            [
                new ExportProblemUnknownValue(ExportProblemSetting.Theme, "42"),
                new ExportProblemOutOfRange(ExportProblemSetting.Padding, ExportCommonOptions.MinPadding, ExportCommonOptions.MaxPadding, 600, ExportProblemUnit.Pixels),
                new ExportProblemTransparencyUnsupported(ExportFormat.Jpeg),
                new ExportProblemOutOfRange(ExportProblemSetting.JpegQuality, ExportRasterOptions.MinJpegQuality, ExportRasterOptions.MaxJpegQuality, 0, ExportProblemUnit.Percent),
            ],
            problems);
        Assert.All(problems, problem => Assert.True(problem.Blocks));
        Assert.Equal(problems.Select(problem => problem.Message), options.Validate());
        Assert.Equal("Unknown theme '42'.", problems[0].Message);
        var exception = Assert.Throws<ExportException>(options.EnsureValid);
        Assert.Equal(problems, exception.Details);
        Assert.Equal(options.Validate(), exception.Problems);
    }

    [Fact]
    public void FormatAndMissingSettingsProblemsAreTyped()
    {
        var unknown = ExportOptions.DefaultFor(ExportFormat.Png) with { Format = (ExportFormat)99 };
        var missing = ExportOptions.DefaultFor(ExportFormat.Pdf) with { Pdf = null!, Svg = null! };

        Assert.Equal([new ExportProblemUnknownValue(ExportProblemSetting.Format, "99")], unknown.FindProblems());
        Assert.Equal(["Unknown export format '99'."], unknown.Validate());
        Assert.Equal([ExportProblemSetting.SvgSettings, ExportProblemSetting.PdfSettings], missing.FindProblems().OfType<ExportProblemSettingsMissing>().Select(problem => problem.Setting));
        Assert.Equal(["The SVG settings are missing.", "The PDF settings are missing."], missing.Validate());
    }

    [Fact]
    public void PlainMessageExceptionsStillListTheirProblems()
    {
        var single = new ExportException("Plain.");
        var several = new ExportException(["One.", "Two."]);

        Assert.Equal(ExportProblemKind.Other, Assert.Single(single.Details).Kind);
        Assert.Equal(["One.", "Two."], several.Details.Select(problem => problem.Message));
        Assert.Equal(several.Problems, several.Details.Select(problem => problem.Message));
    }

    [Fact]
    public void RasterSizingGivesScaleAndFileResolution()
    {
        var byDpi = new ExportRasterOptions { Sizing = ExportRasterSizing.Dpi, Dpi = 300 };
        var byScale = new ExportRasterOptions { Scale = 2 };

        Assert.Equal(3.125, byDpi.EffectiveScale);
        Assert.Equal(300, byDpi.EffectiveDpi);
        Assert.Equal(2, byScale.EffectiveScale);
        Assert.Equal(192, byScale.EffectiveDpi);
        Assert.Equal([1d, 2, 3, 4], ExportRasterOptions.ScalePresets);
        Assert.Equal([72, 96, 150, 300], ExportRasterOptions.DpiPresets);
    }

    [Fact]
    public void ThemeAndTitleResolveAgainstTheAppAndDocument()
    {
        Assert.Equal(PaletteTheme.Dark, new ExportCommonOptions().ResolveTheme(PaletteTheme.Dark));
        Assert.Equal(PaletteTheme.Light, new ExportCommonOptions { Theme = ExportTheme.Light }.ResolveTheme(PaletteTheme.Dark));
        Assert.Equal(PaletteTheme.Dark, new ExportCommonOptions { Theme = ExportTheme.Dark }.ResolveTheme(PaletteTheme.Light));
        Assert.Equal("Orders", new ExportPdfOptions().ResolveTitle("Orders"));
        Assert.Equal("Orders", new ExportPdfOptions { Title = "  " }.ResolveTitle("Orders"));
        Assert.Equal("Pipeline", new ExportPdfOptions { Title = "Pipeline" }.ResolveTitle("Orders"));
    }

    [Theory]
    [MemberData(nameof(AllFormats))]
    public void SerializationRoundTripsEverySetting(ExportFormat format)
    {
        var serializer = new ExportOptionsSerializer();
        var options = Customized(format);

        var restored = serializer.Deserialize(serializer.Serialize(options));

        Assert.Equal(options, restored);
    }

    [Fact]
    public void SerializedSettingsAreReadableJson()
    {
        var json = new ExportOptionsSerializer().Serialize(Customized(ExportFormat.Pdf));

        Assert.Contains("\"format\": \"Pdf\"", json, StringComparison.Ordinal);
        Assert.Contains("\"customColor\": \"#123456\"", json, StringComparison.Ordinal);
        Assert.Contains("\"pageSize\": \"A3\"", json, StringComparison.Ordinal);
        Assert.DoesNotContain("effective", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("formatInfo", json, StringComparison.Ordinal);
    }

    [Fact]
    public void MissingMembersKeepTheirDefaults()
    {
        var options = new ExportOptionsSerializer().Deserialize("{ \"format\": \"Jpeg\", \"raster\": { \"jpegQuality\": 75 } }");

        Assert.Equal(ExportFormat.Jpeg, options.Format);
        Assert.Equal(75, options.Raster.JpegQuality);
        Assert.Equal(ExportRasterOptions.DefaultScale, options.Raster.Scale);
        Assert.Equal(new ExportCommonOptions(), options.Common);
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("null")]
    [InlineData("{ \"format\": \"Webp\" }")]
    [InlineData("{ \"format\": \"Jpeg\", \"raster\": { \"jpegQuality\": 500 } }")]
    [InlineData("{ \"common\": { \"background\": { \"kind\": \"Custom\", \"customColor\": \"#12\" } } }")]
    [InlineData("{ \"format\": \"Bmp\", \"common\": { \"background\": { \"kind\": \"Transparent\" } } }")]
    public void UnusableSettingsAreRejected(string json) =>
        Assert.Throws<ExportException>(() => new ExportOptionsSerializer().Deserialize(json));

    private static ExportOptions Transparent(ExportFormat format)
    {
        var options = ExportOptions.DefaultFor(format);
        return options with { Common = options.Common with { Background = ExportBackground.Of(ExportBackgroundKind.Transparent) } };
    }

    private static ExportOptions Customized(ExportFormat format) => ExportOptions.DefaultFor(format) with
    {
        Common = new ExportCommonOptions
        {
            Scope = ExportScope.Selection,
            Theme = ExportTheme.Dark,
            Padding = 12.5,
            Background = ExportBackground.Custom(PaletteRgb.Parse("#123456")),
            IncludeDots = true,
        },
        Raster = new ExportRasterOptions { Sizing = ExportRasterSizing.Dpi, Scale = 3, Dpi = 300, JpegQuality = 70 },
        Svg = new ExportSvgOptions { TextMode = ExportTextMode.Outlines, EmbedImages = false, IncludeBackground = false },
        Pdf = new ExportPdfOptions
        {
            PageSize = ExportPdfPageSize.A3,
            Orientation = ExportPdfOrientation.Landscape,
            MarginMm = 15,
            FitToPage = false,
            TextMode = ExportTextMode.Outlines,
            Title = "Order \"pipeline\"",
        },
    };
}
