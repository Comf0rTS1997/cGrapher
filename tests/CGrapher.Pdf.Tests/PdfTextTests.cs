using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using CGrapher.Pdf.Tests.Parsing;
using CGrapher.Pdf.Tests.Support;

namespace CGrapher.Pdf.Tests;

public sealed partial class PdfTextTests
{
    private static readonly PdfTextStyle plain = new(12, false, PdfFontSimulation.None);

    [Fact]
    public void TextIsAType0FontWithIdentityEncodingAndAnEmbeddedSubset()
    {
        var file = DrawSegoe("Hello", plain);
        var type0 = file.Dictionary(file.PageResources(0, "Font")["F1"]);
        var descendant = file.Dictionary(((List<object?>)type0["DescendantFonts"]!)[0]);
        var descriptor = file.Dictionary(descendant["FontDescriptor"]);
        var fontFile = file.Stream(descriptor["FontFile2"]);

        Assert.Equal("Type0", type0.NameOf("Subtype"));
        Assert.Equal("Identity-H", type0.NameOf("Encoding"));
        Assert.Equal("CIDFontType2", descendant.NameOf("Subtype"));
        Assert.Equal("Identity", descendant.NameOf("CIDToGIDMap"));
        Assert.Equal(type0.NameOf("BaseFont"), descriptor.NameOf("FontName"));
        Assert.Equal((long)fontFile.Decoded.Length, fontFile.Dictionary["Length1"]);
        Assert.Equal("Adobe", ((PdfTestString)file.Dictionary(descendant["CIDSystemInfo"])["Registry"]!).Text);
    }

    [Fact]
    public void DescriptorHoldsTheFontMetrics()
    {
        var font = PdfTestFonts.SegoeUi();
        var file = DrawSegoe("Metrics", plain);
        var type0 = file.Dictionary(file.PageResources(0, "Font")["F1"]);
        var descriptor = file.Dictionary(file.Dictionary(((List<object?>)type0["DescendantFonts"]!)[0])["FontDescriptor"]);
        var scale = 1000.0 / font.UnitsPerEm;

        Assert.Equal(32L, descriptor["Flags"]);
        Assert.Equal(0.0, Convert.ToDouble(descriptor["ItalicAngle"], CultureInfo.InvariantCulture));
        Assert.Equal((long)Math.Round(font.Metrics.Ascent * scale), descriptor["Ascent"]);
        Assert.Equal((long)Math.Round(font.Metrics.Descent * scale), descriptor["Descent"]);
        Assert.True((long)descriptor["CapHeight"]! > 600);
        Assert.True((long)descriptor["StemV"]! > 50);
        Assert.Equal(4, ((List<object?>)descriptor["FontBBox"]!).Count);
    }

    [Fact]
    public void WidthsListEveryShownGlyphInThousandthsOfAnEm()
    {
        var font = PdfTestFonts.SegoeUi();
        var file = DrawSegoe("abcxyz", plain);
        var widths = Widths(file);

        foreach (var character in "abcxyz")
        {
            font.TryGetGlyph(character, out var glyph);
            Assert.Equal(font.AdvanceWidth(glyph) * 1000.0 / font.UnitsPerEm, widths[glyph], 3);
        }

        Assert.Equal(6, widths.Count);
    }

    [Fact]
    public void ToUnicodeMapsEachGlyphBackToItsCharacter()
    {
        var font = PdfTestFonts.SegoeUi();
        var file = DrawSegoe("Größe ΩЖ", plain);
        var map = ToUnicode(file);

        foreach (var character in "Größe ΩЖ")
        {
            font.TryGetGlyph(character, out var glyph);
            Assert.Equal(character.ToString(), map[glyph]);
        }
    }

    [Fact]
    public void ToUnicodeWritesCharactersBeyondTheBmpAsSurrogatePairs()
    {
        var document = PdfTestDocuments.Create();
        var font = document.AddFont(PdfTrueTypeFont.Parse(PdfTestFonts.Synthetic(new PdfTestFontOptions { WithEmoji = true })));
        var run = font.CreateRun("A😀");
        document.AddPage(100, 100).Canvas.DrawText(run, plain, 0, 50);

        var file = PdfTestDocuments.SaveAndParse(document);
        var cmap = Encoding.ASCII.GetString(file.Stream(file.Dictionary(file.PageResources(0, "Font")["F1"])["ToUnicode"]).Decoded);
        var map = ToUnicode(file);

        Assert.True(run.IsComplete);
        Assert.Equal("😀", map[PdfTestFonts.EmojiGlyph]);
        Assert.Contains("<0003> <D83DDE00>", cmap, StringComparison.Ordinal);
        Assert.Contains("begincmap", cmap, StringComparison.Ordinal);
    }

    [Fact]
    public void ShownGlyphsAreTwoByteCodesInAFlippedTextMatrix()
    {
        var font = PdfTestFonts.SegoeUi();
        var file = DrawSegoe("Hi", plain);
        var operations = file.PageOperations(0).Skip(1).ToList();
        font.TryGetGlyph('H', out var h);
        font.TryGetGlyph('i', out var i);

        Assert.Equal(["BT", "Tf", "Tm", "Tj", "ET"], operations.Operators());
        Assert.Equal("/F1 12 Tf", operations[1].ToString());
        Assert.Equal("1 0 0 -1 10 40 Tm", operations[2].ToString());
        Assert.Equal(new byte[] { (byte)(h >> 8), (byte)h, (byte)(i >> 8), (byte)i }, ((PdfTestString)operations[3].Operands[0]!).Bytes);
    }

    [Fact]
    public void MissingGlyphsAreReportedAndCannotBeDrawn()
    {
        var document = PdfTestDocuments.Create();
        var font = document.AddFont(PdfTestFonts.SegoeUi());
        var canvas = document.AddPage(100, 100).Canvas;

        var run = font.CreateRun("A日😀b");

        Assert.False(run.IsComplete);
        Assert.Equal([new Rune('日'), new Rune(0x1F600)], run.MissingCharacters);
        Assert.Equal(2, run.Glyphs.Count);
        var exception = Assert.Throws<InvalidOperationException>(() => canvas.DrawText(run, plain, 0, 0));
        Assert.Contains("U+65E5, U+1F600", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void RunWidthIsTheSumOfAdvances()
    {
        var program = PdfTrueTypeFont.Parse(PdfTestFonts.Synthetic(new PdfTestFontOptions()));
        var run = PdfTestDocuments.Create().AddFont(program).CreateRun("ABA");

        Assert.Equal(3 * PdfTestFonts.SyntheticAdvance * 10.0 / PdfTestFonts.SyntheticUnitsPerEm, run.Width(10), 9);
    }

    [Fact]
    public void UnderlineIsAFilledRectangleFromThePostMetrics()
    {
        var document = PdfTestDocuments.Create();
        var font = document.AddFont(PdfTrueTypeFont.Parse(PdfTestFonts.Synthetic(new PdfTestFontOptions())));
        document.AddPage(100, 100).Canvas.DrawText(font.CreateRun("AA"), new PdfTextStyle(10, true, PdfFontSimulation.None), 5, 50);

        var operations = PdfTestDocuments.SaveAndParse(document).PageOperations(0).Skip(1).ToList();

        Assert.Equal(["BT", "Tf", "Tm", "Tj", "ET", "re", "f"], operations.Operators());
        Assert.Equal("5 51 12 0.5 re", operations[5].ToString());
    }

    [Fact]
    public void SimulatedBoldOutlinesGlyphsInTheFillColour()
    {
        var document = PdfTestDocuments.Create();
        var font = document.AddFont(PdfTestFonts.SegoeUi());
        var canvas = document.AddPage(100, 100).Canvas;
        canvas.SetFillColor(new PdfColor(255, 0, 0));
        canvas.DrawText(font.CreateRun("B"), new PdfTextStyle(10, false, PdfFontSimulation.Bold), 0, 50);

        var operations = PdfTestDocuments.SaveAndParse(document).PageOperations(0).Skip(1).ToList();

        Assert.Equal(["rg", "q", "RG", "w", "j", "BT", "Tf", "Tr", "Tm", "Tj", "ET", "Q"], operations.Operators());
        Assert.Equal("1 0 0 RG", operations[2].ToString());
        Assert.Equal("2 Tr", operations[7].ToString());
    }

    [Fact]
    public void SimulatedItalicSlantsTheTextMatrix()
    {
        var file = DrawSegoe("I", new PdfTextStyle(10, false, PdfFontSimulation.Italic));
        var matrix = file.PageOperations(0).Single(operation => operation.Operator == "Tm");

        Assert.Equal(0.2126, matrix.Number(2));
        Assert.Equal(-1, matrix.Number(3));
    }

    [Fact]
    public void GlyphsAreRecordedOnlyWhenDrawn()
    {
        var document = PdfTestDocuments.Create();
        var font = document.AddFont(PdfTestFonts.SegoeUi());
        font.CreateRun("Measured but never drawn");
        document.AddPage(100, 100).Canvas.DrawText(font.CreateRun("x"), plain, 0, 50);

        var file = PdfTestDocuments.SaveAndParse(document);

        Assert.Single(Widths(file));
    }

    [Fact]
    public void UnusedFontsWriteNothing()
    {
        var document = PdfTestDocuments.Create();
        document.AddFont(PdfTestFonts.SegoeUi());
        document.AddPage(100, 100);

        var file = PdfTestDocuments.SaveAndParse(document);

        Assert.DoesNotContain(file.Objects.Values, value => value is PdfTestDictionary dictionary && dictionary.NameOf("Type") == "Font");
    }

    [GeneratedRegex(@"<([0-9A-F]{4})> <([0-9A-F]+)>")]
    private static partial Regex BfChar();

    private static PdfTestFile DrawSegoe(string text, PdfTextStyle style)
    {
        var document = PdfTestDocuments.Create();
        var font = document.AddFont(PdfTestFonts.SegoeUi());
        document.AddPage(200, 100).Canvas.DrawText(font.CreateRun(text), style, 10, 40);
        return PdfTestDocuments.SaveAndParse(document);
    }

    private static Dictionary<int, double> Widths(PdfTestFile file)
    {
        var type0 = file.Dictionary(file.PageResources(0, "Font")["F1"]);
        var widths = (List<object?>)file.Dictionary(((List<object?>)type0["DescendantFonts"]!)[0])["W"]!;
        var result = new Dictionary<int, double>();
        for (var i = 0; i < widths.Count; i += 2)
        {
            var first = Convert.ToInt32(widths[i], CultureInfo.InvariantCulture);
            var run = (List<object?>)widths[i + 1]!;
            for (var j = 0; j < run.Count; j++)
            {
                result[first + j] = Convert.ToDouble(run[j], CultureInfo.InvariantCulture);
            }
        }

        return result;
    }

    private static Dictionary<int, string> ToUnicode(PdfTestFile file)
    {
        var type0 = file.Dictionary(file.PageResources(0, "Font")["F1"]);
        var cmap = Encoding.ASCII.GetString(file.Stream(type0["ToUnicode"]).Decoded);
        return BfChar().Matches(cmap).ToDictionary(
            match => int.Parse(match.Groups[1].Value, NumberStyles.HexNumber, CultureInfo.InvariantCulture),
            match => Encoding.BigEndianUnicode.GetString(Convert.FromHexString(match.Groups[2].Value)));
    }
}
