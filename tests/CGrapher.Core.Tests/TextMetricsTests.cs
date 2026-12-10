using CGrapher.Core.Model;
using static CGrapher.Core.Tests.TestDiagrams;

namespace CGrapher.Core.Tests;

public sealed class TextMetricsTests
{
    private const int Precision = 9;
    private const string Mono = "Cascadia Mono";

    [Fact]
    public void DefaultMetricsMatchTheDesignSizes()
    {
        var metrics = DiagramTextMetrics.Default;

        Assert.Equal(("Segoe UI Variable Text", 14d), (metrics.DefaultFamily, metrics.DefaultSize));
        Assert.Equal(14, metrics.DefaultSizeOf(DiagramTextRole.ShapeLabel));
        Assert.Equal(16, metrics.DefaultSizeOf(DiagramTextRole.TextNode));
        Assert.Equal(12, metrics.DefaultSizeOf(DiagramTextRole.WireLabel));
        Assert.Equal(12, metrics.DefaultSizeOf(DiagramTextRole.SectionTitle));
        Assert.Equal(new DiagramTextChip(12, 18, 6), metrics.WireChip(DiagramTextStyle.Plain));
        Assert.Equal(new DiagramTextChip(12, 22, 8), metrics.SectionChip);
    }

    [Theory]
    [InlineData(18)]
    [InlineData(10)]
    public void TextFollowingTheDefaultScalesWithItAtTheDesignRatios(double size)
    {
        var metrics = new DiagramTextMetrics(Mono, size);
        var ratio = size / 14;

        Assert.Equal(size, metrics.DefaultSizeOf(DiagramTextRole.ShapeLabel), Precision);
        Assert.Equal(16 * ratio, metrics.DefaultSizeOf(DiagramTextRole.TextNode), Precision);
        Assert.Equal(12 * ratio, metrics.DefaultSizeOf(DiagramTextRole.WireLabel), Precision);
        Assert.Equal(12 * ratio, metrics.DefaultSizeOf(DiagramTextRole.SectionTitle), Precision);
        AssertChip(12 * ratio, 18 * ratio, 6 * ratio, metrics.WireChip(DiagramTextStyle.Plain));
        AssertChip(12 * ratio, 22 * ratio, 8 * ratio, metrics.SectionChip);
        Assert.Equal(Mono, metrics.FamilyOf(DiagramTextStyle.Plain));
    }

    [Fact]
    public void AnExplicitFontIsTheAbsoluteFontOfThatText()
    {
        var metrics = new DiagramTextMetrics(Mono, 18);
        var style = DiagramTextStyle.Plain with { FontFamily = "Georgia", FontSize = 24 };

        Assert.Equal("Georgia", metrics.FamilyOf(style));
        Assert.Equal(24, metrics.SizeOf(DiagramTextRole.ShapeLabel, style));
        Assert.Equal(24, metrics.SizeOf(DiagramTextRole.TextNode, style));
        Assert.Equal(new DiagramTextChip(24, 36, 12), metrics.WireChip(style));
        Assert.Equal(18, metrics.SizeOf(DiagramTextRole.ShapeLabel, DiagramTextStyle.Plain));
    }

    [Fact]
    public void NodesPickTheirRoleFromTheirKindAndSectionsAlwaysFollowTheDefault()
    {
        var metrics = new DiagramTextMetrics(Mono, 21);
        var sized = DiagramTextStyle.Plain with { FontFamily = "Georgia", FontSize = 30 };
        var shape = Rect("n1", 0, 0, 100, 50);
        var text = Node("n2", DiagramNodeKind.Text, 0, 0, 100, 50);
        var section = Section("s1", 0, 0, 400, 300) with { TextStyle = sized };

        Assert.Equal(DiagramTextRole.ShapeLabel, DiagramTextMetrics.RoleOf(shape));
        Assert.Equal(DiagramTextRole.TextNode, DiagramTextMetrics.RoleOf(text));
        Assert.Equal(DiagramTextRole.SectionTitle, DiagramTextMetrics.RoleOf(section));
        Assert.Equal(21, metrics.SizeOf(shape));
        Assert.Equal(24, metrics.SizeOf(text), Precision);
        Assert.Equal(30, metrics.SizeOf(shape with { TextStyle = sized }));
        Assert.Equal("Georgia", metrics.FamilyOf(text with { TextStyle = sized }));
        Assert.Equal(metrics.SectionChip.FontSize, metrics.SizeOf(section));
        Assert.Equal(Mono, metrics.FamilyOf(section));
    }

    [Theory]
    [InlineData(7.99)]
    [InlineData(72.01)]
    [InlineData(double.NaN)]
    public void MetricsRejectADefaultSizeOutsideTheRange(double size)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new DiagramTextMetrics(Mono, size));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void MetricsRejectAnEmptyDefaultFamily(string family)
    {
        Assert.Throws<ArgumentException>(() => new DiagramTextMetrics(family, 14));
    }

    [Fact]
    public void FontSizesClampToTheRangeAndRejectNonFiniteValues()
    {
        Assert.Equal((8d, 72d), (DiagramTextStyle.MinFontSize, DiagramTextStyle.MaxFontSize));
        Assert.Equal(DiagramTextStyle.MinFontSize, DiagramTextStyle.ClampFontSize(1));
        Assert.Equal(DiagramTextStyle.MaxFontSize, DiagramTextStyle.ClampFontSize(500));
        Assert.Equal(10.5, DiagramTextStyle.ClampFontSize(10.5));
        Assert.True(DiagramTextStyle.IsValidFontSize(DiagramTextStyle.MaxFontSize));
        Assert.False(DiagramTextStyle.IsValidFontSize(double.PositiveInfinity));
        Assert.Throws<ArgumentOutOfRangeException>(() => DiagramTextStyle.ClampFontSize(double.NaN));
        Assert.True(DiagramTextStyle.IsValidFontFamily("Georgia"));
        Assert.False(DiagramTextStyle.IsValidFontFamily(" "));
        Assert.False(DiagramTextStyle.IsValidFontFamily(null));
    }

    [Fact]
    public void FontFieldsTakePartInTextStyleEquality()
    {
        var plain = DiagramTextStyle.Plain;
        var sized = plain with { FontSize = 20 };

        Assert.Null(plain.FontFamily);
        Assert.Null(plain.FontSize);
        Assert.NotEqual(plain, sized);
        Assert.Equal(sized, DiagramTextStyle.Plain with { FontSize = 20 });
        Assert.Equal(sized.GetHashCode(), (DiagramTextStyle.Plain with { FontSize = 20 }).GetHashCode());
        Assert.NotEqual(plain, plain with { FontFamily = "Georgia" });
    }

    [Fact]
    public void FontSummaryReportsSharedValuesOrMixed()
    {
        var georgia = DiagramTextStyle.Plain with { FontFamily = "Georgia", FontSize = 20 };
        var georgiaBold = DiagramTextStyle.BoldOnly with { FontFamily = "Georgia" };

        var shared = DiagramTextFontSummary.Of([georgia, georgia with { Italic = true }]);
        var mixed = DiagramTextFontSummary.Of([georgia, georgiaBold, DiagramTextStyle.Plain]);
        var defaults = DiagramTextFontSummary.Of([DiagramTextStyle.Plain, DiagramTextStyle.BoldOnly]);

        Assert.Equal(new DiagramTextFontSummary(true, "Georgia", true, 20), shared);
        Assert.Equal(new DiagramTextFontSummary(false, null, false, null), mixed);
        Assert.Equal(new DiagramTextFontSummary(true, null, true, null), defaults);
        Assert.Equal(new DiagramTextFontSummary(true, "Georgia", false, null), DiagramTextFontSummary.Of([georgia, georgiaBold]));
        Assert.Throws<ArgumentException>(() => DiagramTextFontSummary.Of([]));
    }

    private static void AssertChip(double fontSize, double height, double paddingX, DiagramTextChip actual)
    {
        Assert.Equal(fontSize, actual.FontSize, Precision);
        Assert.Equal(height, actual.Height, Precision);
        Assert.Equal(paddingX, actual.PaddingX, Precision);
    }
}
