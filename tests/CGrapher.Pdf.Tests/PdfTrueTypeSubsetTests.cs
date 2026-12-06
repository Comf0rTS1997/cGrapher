using System.Buffers.Binary;
using System.Text;
using CGrapher.Pdf.Tests.Support;

namespace CGrapher.Pdf.Tests;

public sealed class PdfTrueTypeSubsetTests
{
    private const string SampleText = "Hello Ä Größe Ω ﬁ 1/2";

    [Fact]
    public void SegoeUiParsesWithItsMetricsAndPermission()
    {
        var font = PdfTestFonts.SegoeUi();

        Assert.Equal("SegoeUI", font.PostScriptName);
        Assert.Equal("Segoe UI", font.FamilyName);
        Assert.Equal(2048, font.UnitsPerEm);
        Assert.True(font.GlyphCount > 1000);
        Assert.Equal(PdfFontEmbedding.Subset, font.Embedding);
        Assert.True(font.UnderlineThickness > 0);
        Assert.True(font.UnderlinePosition < 0);
        Assert.True(font.TryGetGlyph('A', out var a) && font.AdvanceWidth(a) > 0);
        Assert.False(font.TryGetGlyph(0x1F600, out _));
    }

    [Fact]
    public void SubsetKeepsGlyphIdsWidthsAndCharacterMap()
    {
        var font = PdfTestFonts.SegoeUi();
        var (glyphs, characters) = Used(font, SampleText);

        var subset = PdfTrueTypeFont.Parse(PdfTrueTypeSubsetter.Subset(font, glyphs, characters));

        Assert.Equal(glyphs.Max() + 1, subset.GlyphCount);
        Assert.Equal(font.UnitsPerEm, subset.UnitsPerEm);
        Assert.Equal(font.PostScriptName, subset.PostScriptName);
        Assert.Equal(font.Embedding, subset.Embedding);
        Assert.Equal((font.UnderlinePosition, font.UnderlineThickness), (subset.UnderlinePosition, subset.UnderlineThickness));
        foreach (var (codePoint, glyph) in characters)
        {
            Assert.True(subset.TryGetGlyph(codePoint, out var mapped), $"U+{codePoint:X4} is not mapped in the subset.");
            Assert.Equal(glyph, mapped);
            Assert.Equal(font.AdvanceWidth(glyph), subset.AdvanceWidth(mapped));
            AssertSameOutline(font, subset, glyph);
        }
    }

    /// <summary>The subset holds the glyph's bytes, padded with zeros to a word boundary.</summary>
    internal static void AssertSameOutline(PdfTrueTypeFont font, PdfTrueTypeFont subset, ushort glyph)
    {
        var original = font.GlyphData(glyph).ToArray();
        var copied = subset.GlyphData(glyph).ToArray();
        Assert.Equal(original, copied.Take(original.Length));
        Assert.True(copied.Length - original.Length < 4 && copied.Skip(original.Length).All(value => value == 0), $"Glyph {glyph} has unexpected bytes after its outline.");
    }

    [Fact]
    public void SubsetDropsUnusedGlyphOutlines()
    {
        var font = PdfTestFonts.SegoeUi();
        var (glyphs, characters) = Used(font, "AB");

        var bytes = PdfTrueTypeSubsetter.Subset(font, glyphs, characters);
        var subset = PdfTrueTypeFont.Parse(bytes);
        font.TryGetGlyph('C', out var c);

        Assert.True(bytes.Length < PdfTestFonts.SegoeUiBytes.Length / 20, $"The subset has {bytes.Length} bytes.");
        Assert.True(c >= subset.GlyphCount || subset.GlyphData(c).IsEmpty);
        Assert.False(subset.TryGetGlyph('C', out _));
    }

    [Fact]
    public void CompositeGlyphComponentsAreKept()
    {
        var font = PdfTestFonts.SegoeUi();
        var composite = FindComposite(font);
        var document = PdfTestDocuments.Create();
        var pdfFont = document.AddFont(font);
        var run = pdfFont.CreateRun(char.ConvertFromUtf32(composite.CodePoint));
        document.AddPage(100, 100).Canvas.DrawText(run, new PdfTextStyle(10, false, PdfFontSimulation.None), 0, 50);

        var subset = PdfTrueTypeFont.Parse(SubsetOf(PdfTestDocuments.SaveAndParse(document)));

        Assert.NotEmpty(font.ComponentsOf(composite.Glyph));
        Assert.All(font.ComponentsOf(composite.Glyph), component => AssertSameOutline(font, subset, component));
        AssertSameOutline(font, subset, composite.Glyph);
    }

    [Fact]
    public void SyntheticCompositeBringsItsComponent()
    {
        var font = PdfTrueTypeFont.Parse(PdfTestFonts.Synthetic(new PdfTestFontOptions()));
        var document = PdfTestDocuments.Create();
        var run = document.AddFont(font).CreateRun("B");
        document.AddPage(100, 100).Canvas.DrawText(run, new PdfTextStyle(10, false, PdfFontSimulation.None), 0, 50);

        var subset = PdfTrueTypeFont.Parse(SubsetOf(PdfTestDocuments.SaveAndParse(document)));

        Assert.Equal([PdfTestFonts.SquareGlyph], font.ComponentsOf(PdfTestFonts.CompositeGlyph));
        Assert.False(subset.GlyphData(PdfTestFonts.SquareGlyph).IsEmpty);
        Assert.False(subset.GlyphData(PdfTestFonts.CompositeGlyph).IsEmpty);
    }

    [Fact]
    public void SubsetTableChecksumsAndHeadAdjustmentAreValid()
    {
        var font = PdfTestFonts.SegoeUi();
        var (glyphs, characters) = Used(font, SampleText);

        var bytes = PdfTrueTypeSubsetter.Subset(font, glyphs, characters);

        Assert.Equal(0, bytes.Length % 4);
        foreach (var (tag, offset, length, checksum) in Directory(bytes))
        {
            var table = bytes.AsSpan(offset, length).ToArray();
            if (tag == "head")
            {
                BinaryPrimitives.WriteUInt32BigEndian(table.AsSpan(8), 0);
            }

            Assert.True(checksum == PdfSfntBuilder.Checksum(table), $"The '{tag}' table checksum is wrong.");
        }

        Assert.Equal(PdfSfntBuilder.ChecksumMagic, PdfSfntBuilder.Checksum(bytes));
    }

    [Fact]
    public void SubsetKeepsHintingAndPermissionTables()
    {
        var font = PdfTestFonts.SegoeUi();
        var (glyphs, characters) = Used(font, "Hinted");

        var tags = Directory(PdfTrueTypeSubsetter.Subset(font, glyphs, characters)).Select(table => table.Tag).ToList();

        Assert.Contains("OS/2", tags);
        Assert.All(new[] { "cvt ", "fpgm", "prep" }.Where(font.HasTable), tag => Assert.Contains(tag, tags));
        Assert.Equal(tags.Order(StringComparer.Ordinal), tags);
    }

    [Fact]
    public void SubsetMapsCharactersBeyondTheBmp()
    {
        var font = PdfTrueTypeFont.Parse(PdfTestFonts.Synthetic(new PdfTestFontOptions { WithEmoji = true }));
        var characters = new Dictionary<int, ushort> { ['A'] = PdfTestFonts.SquareGlyph, [PdfTestFonts.Emoji] = PdfTestFonts.EmojiGlyph };

        var subset = PdfTrueTypeFont.Parse(PdfTrueTypeSubsetter.Subset(font, new HashSet<ushort> { 1, 3 }, characters));

        Assert.True(subset.TryGetGlyph(PdfTestFonts.Emoji, out var emoji));
        Assert.Equal(PdfTestFonts.EmojiGlyph, emoji);
        Assert.True(subset.TryGetGlyph('A', out var a));
        Assert.Equal(PdfTestFonts.SquareGlyph, a);
    }

    internal static (HashSet<ushort> Glyphs, Dictionary<int, ushort> Characters) Used(PdfTrueTypeFont font, string text)
    {
        var glyphs = new HashSet<ushort>();
        var characters = new Dictionary<int, ushort>();
        foreach (var rune in text.EnumerateRunes())
        {
            Assert.True(font.TryGetGlyph(rune.Value, out var glyph), $"Segoe UI has no glyph for U+{rune.Value:X4}.");
            glyphs.Add(glyph);
            characters.TryAdd(rune.Value, glyph);
            glyphs.UnionWith(font.ComponentsOf(glyph));
        }

        return (glyphs, characters);
    }

    internal static byte[] SubsetOf(Parsing.PdfTestFile file)
    {
        var font = file.Dictionary(file.PageResources(0, "Font")["F1"]);
        var descendant = file.Dictionary(((List<object?>)font["DescendantFonts"]!)[0]);
        var descriptor = file.Dictionary(descendant["FontDescriptor"]);
        return file.Stream(descriptor["FontFile2"]).Decoded;
    }

    private static (int CodePoint, ushort Glyph) FindComposite(PdfTrueTypeFont font)
    {
        foreach (var codePoint in "ÄÖÜäöüéèàçñÅå")
        {
            if (font.TryGetGlyph(codePoint, out var glyph) && font.ComponentsOf(glyph).Count > 0)
            {
                return (codePoint, glyph);
            }
        }

        throw new InvalidOperationException("Segoe UI has no composite accented letter to test with.");
    }

    private static List<(string Tag, int Offset, int Length, uint Checksum)> Directory(byte[] font)
    {
        var count = BinaryPrimitives.ReadUInt16BigEndian(font.AsSpan(4));
        var tables = new List<(string, int, int, uint)>();
        for (var i = 0; i < count; i++)
        {
            var record = font.AsSpan(12 + (i * 16));
            tables.Add((
                Encoding.ASCII.GetString(record[..4]),
                (int)BinaryPrimitives.ReadUInt32BigEndian(record[8..]),
                (int)BinaryPrimitives.ReadUInt32BigEndian(record[12..]),
                BinaryPrimitives.ReadUInt32BigEndian(record[4..])));
        }

        return tables;
    }
}
