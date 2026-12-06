using System.Globalization;
using System.Xml.Linq;
using CGrapher.Core.Export;
using CGrapher.Core.Model;
using static CGrapher.Core.Tests.Export.ExportTestScenes;
using static CGrapher.Core.Tests.TestDiagrams;

namespace CGrapher.Core.Tests.Export;

public sealed class ExportSvgWriterTests
{
    private static readonly XNamespace svg = "http://www.w3.org/2000/svg";
    private static readonly XNamespace xlink = "http://www.w3.org/1999/xlink";

    [Fact]
    public void WritesAWellFormedDocumentSizedToTheScene()
    {
        var scene = Build(Sample(), LightOptions(ExportFormat.Svg));

        var text = Write(scene, new ExportSvgOptions());
        var root = XDocument.Parse(text).Root!;

        Assert.StartsWith("<?xml version=\"1.0\" encoding=\"utf-8\"?>", text, StringComparison.Ordinal);
        Assert.Equal(svg + "svg", root.Name);
        Assert.Equal($"0 0 {Format(scene.Width)} {Format(scene.Height)}", (string?)root.Attribute("viewBox"));
        Assert.Equal(Format(scene.Width), (string?)root.Attribute("width"));
        Assert.Equal("#fbfbfb", (string?)root.Elements(svg + "rect").First().Attribute("fill"));
        Assert.Equal(9, root.Descendants(svg + "text").Count(element => element.Attribute("text-anchor") is not null));
    }

    [Fact]
    public void EscapesMarkupCharactersAndSplitsLines()
    {
        var label = "a<b & c>\"d'\ne";
        var document = Document([Rect("n1", 0, 0, 300, 80) with { Label = label }]);

        var text = Write(Build(document, LightOptions(ExportFormat.Svg)), new ExportSvgOptions());
        var spans = XDocument.Parse(text).Descendants(svg + "tspan").Select(span => span.Value).ToArray();

        Assert.Equal(["a<b & c>\"d'", "e"], spans);
        Assert.Contains("a&lt;b &amp; c&gt;\"d'", text, StringComparison.Ordinal);
        Assert.Equal("preserve", (string?)XDocument.Parse(text).Descendants(svg + "text").Single().Attribute(XNamespace.Xml + "space"));
    }

    [Fact]
    public void DropsCharactersXmlCannotHold()
    {
        var document = Document([Rect("n1", 0, 0, 300, 80) with { Label = "x\u0001y😀" }]);

        var text = Write(Build(document, LightOptions(ExportFormat.Svg)), new ExportSvgOptions());

        Assert.Equal("xy😀", XDocument.Parse(text).Descendants(svg + "tspan").Single().Value);
    }

    [Fact]
    public void WritesStrokeStylesLikeTheCanvas()
    {
        var root = XDocument.Parse(Write(Build(Sample(), LightOptions(ExportFormat.Svg)), new ExportSvgOptions())).Root!;
        var paths = root.Descendants(svg + "path").ToArray();

        var dashed = Assert.Single(paths, path => path.Attribute("stroke-dasharray") is not null);
        Assert.Equal("6 5", (string?)dashed.Attribute("stroke-dasharray"));
        Assert.Equal("round", (string?)dashed.Attribute("stroke-linecap"));
        Assert.Equal("round", (string?)dashed.Attribute("stroke-linejoin"));
        var shape = paths.First(path => (string?)path.Attribute("stroke-width") == "1.5");
        Assert.Equal("miter", (string?)shape.Attribute("stroke-linejoin"));
        Assert.Equal("10", (string?)shape.Attribute("stroke-miterlimit"));
        var section = root.Elements(svg + "rect").ElementAt(1);
        Assert.Equal("10", (string?)section.Attribute("rx"));
        Assert.Equal("0.549", (string?)section.Attribute("fill-opacity"));
        Assert.Equal("0.4", (string?)section.Attribute("stroke-opacity"));
    }

    [Fact]
    public void FillImagesAreClippedToTheShapeOutline()
    {
        var document = Document([Rect("n1", 0, 0, 100, 60) with { ImageId = ImageId, ImageMode = DiagramImageMode.Fill }]);
        AddImage(document);

        var root = XDocument.Parse(Write(Build(document, LightOptions(ExportFormat.Svg)), new ExportSvgOptions())).Root!;

        var image = Assert.Single(root.Descendants(svg + "image"));
        Assert.Equal("xMidYMid slice", (string?)image.Attribute("preserveAspectRatio"));
        Assert.StartsWith("data:image/png;base64,", (string?)image.Attribute(xlink + "href"), StringComparison.Ordinal);
        var clipId = ClipId(image);
        var clipPath = Assert.Single(root.Descendants(svg + "clipPath"), element => (string?)element.Attribute("id") == clipId);
        Assert.Single(clipPath.Elements(svg + "path"));
    }

    [Fact]
    public void ImagesCanBeLeftOut()
    {
        var document = Document([Rect("n1", 0, 0, 100, 60) with { ImageId = ImageId, ImageMode = DiagramImageMode.Icon }]);
        AddImage(document);
        var scene = Build(document, LightOptions(ExportFormat.Svg));

        var embedded = XDocument.Parse(Write(scene, new ExportSvgOptions()));
        var omitted = XDocument.Parse(Write(scene, new ExportSvgOptions { EmbedImages = false }));

        Assert.Single(embedded.Descendants(svg + "image"));
        Assert.Empty(omitted.Descendants(svg + "image"));
    }

    [Fact]
    public void OutlineModeDrawsTextWithTheInjectedGlyphOutlines()
    {
        var outlines = new ExportTestGlyphOutlines();
        var document = Document([Rect("n1", 0, 0, 300, 80) with { Label = "Hi there" }]);
        var scene = Build(document, LightOptions(ExportFormat.Svg));

        var root = XDocument.Parse(new ExportSvgWriter(outlines).Write(scene, new ExportSvgOptions { TextMode = ExportTextMode.Outlines })).Root!;

        Assert.Empty(root.Descendants(svg + "text"));
        Assert.Equal(["Hi there"], outlines.Lines);
        var glyphs = Assert.Single(root.Descendants(svg + "path"), path => path.Attribute("transform") is not null);
        Assert.StartsWith("translate(", (string?)glyphs.Attribute("transform"), StringComparison.Ordinal);
        Assert.Equal(7, ((string)glyphs.Attribute("d")!).Count(command => command == 'M'));
        Assert.Equal("#000000", (string?)glyphs.Parent!.Attribute("fill"));
        Assert.Equal("0.894", (string?)glyphs.Parent.Attribute("fill-opacity"));
    }

    [Fact]
    public void TextModeWritesTheCanvasFontAndStyle()
    {
        var root = XDocument.Parse(Write(Build(Sample(), LightOptions(ExportFormat.Svg)), new ExportSvgOptions())).Root!;
        var texts = root.Descendants(svg + "text").ToArray();

        Assert.All(texts, text => Assert.StartsWith("'Segoe UI Variable Text', ", (string?)text.Attribute("font-family"), StringComparison.Ordinal));
        var title = Assert.Single(texts, text => text.Value == "Order pipeline · draft");
        Assert.Equal("600", (string?)title.Attribute("font-weight"));
        Assert.Equal("16", (string?)title.Attribute("font-size"));
        Assert.Equal("middle", (string?)title.Attribute("text-anchor"));
        Assert.NotNull(title.Attribute("clip-path"));
    }

    [Fact]
    public void SectionClipsNestOneGroupPerAncestorAndAreShared()
    {
        var document = Document(
        [
            TestDiagrams.Section("outer", 0, 0, 400, 300),
            TestDiagrams.Section("inner", 200, 100, 300, 100) with { ParentId = "outer" },
            Rect("n1", 350, 120, 200, 50) with { ParentId = "inner" },
            Rect("n2", 380, 150, 100, 30) with { ParentId = "inner" },
        ]);
        document.AddWire(TestDiagrams.Wire("w1", Attached("n1"), Attached("n2")));

        var root = XDocument.Parse(Write(Build(document, LightOptions(ExportFormat.Svg)), new ExportSvgOptions())).Root!;

        var outerGroups = root.Elements(svg + "g").ToArray();
        Assert.Equal(2, outerGroups.Length);
        Assert.All(outerGroups, group => Assert.Single(group.Elements(svg + "g")));
        Assert.Equal(ClipId(outerGroups[0]), ClipId(outerGroups[1]));
        Assert.Equal(ClipId(outerGroups[0].Elements(svg + "g").Single()), ClipId(outerGroups[1].Elements(svg + "g").Single()));
        Assert.Equal(2, root.Descendants(svg + "clipPath").Count(clip => clip.Parent!.Parent == root && clip.Elements(svg + "path").Any()));
        Assert.All(root.Elements(svg + "path"), path => Assert.Null(path.Attribute("clip-path")));
    }

    [Fact]
    public void DotGridIsAPatternFilledRect()
    {
        var options = WithCommon(LightOptions(ExportFormat.Svg), common => common with { IncludeDots = true });

        var root = XDocument.Parse(Write(Build(Sample(), options), new ExportSvgOptions())).Root!;

        var pattern = Assert.Single(root.Descendants(svg + "pattern"));
        Assert.Equal("100", (string?)pattern.Attribute("width"));
        Assert.Equal(26, pattern.Elements(svg + "circle").Count());
        Assert.Contains(root.Elements(svg + "rect"), rect => (string?)rect.Attribute("fill") == $"url(#{(string?)pattern.Attribute("id")})");
    }

    [Fact]
    public void BackgroundIsLeftOutWhenTheSceneHasNone()
    {
        var options = LightOptions(ExportFormat.Svg);
        var scene = Build(Sample(), options with { Svg = options.Svg with { IncludeBackground = false } });

        var root = XDocument.Parse(Write(scene, new ExportSvgOptions())).Root!;

        Assert.DoesNotContain(root.Elements(svg + "rect"), rect => (string?)rect.Attribute("width") == Format(scene.Width));
        Assert.Contains(root.Elements(svg + "rect"), rect => (string?)rect.Attribute("fill") == "#fbfbfb");
    }

    [Fact]
    public void NumbersIgnoreTheCurrentCulture()
    {
        var scene = Build(Sample(), LightOptions(ExportFormat.Svg));
        var original = CultureInfo.CurrentCulture;
        string text;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");
            text = Write(scene, new ExportSvgOptions());
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }

        Assert.Equal(text, Write(scene, new ExportSvgOptions()));
        Assert.Contains("stroke-width=\"1.5\"", text, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(1.23456, "1.235")]
    [InlineData(2, "2")]
    [InlineData(-0.0001, "0")]
    [InlineData(-12.5, "-12.5")]
    [InlineData(1e7, "10000000")]
    public void NumberFormatIsInvariantAndTrimmed(double value, string expected) => Assert.Equal(expected, ExportNumberFormat.Format(value));

    [Fact]
    public void NumberFormatRejectsNonFiniteValues() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => ExportNumberFormat.Format(double.NaN));

    private static string Write(ExportScene scene, ExportSvgOptions options) => new ExportSvgWriter(new ExportTestGlyphOutlines()).Write(scene, options);

    private static string Format(double value) => ExportNumberFormat.Format(value);

    private static string ClipId(XElement element)
    {
        var reference = (string?)element.Attribute("clip-path") ?? throw new InvalidOperationException("The element is not clipped.");
        return reference["url(#".Length..^1];
    }
}
