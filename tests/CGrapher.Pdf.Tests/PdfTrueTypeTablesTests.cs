using CGrapher.Pdf.Tests.Support;

namespace CGrapher.Pdf.Tests;

public sealed class PdfTrueTypeTablesTests
{
    // Table bytes are only placeholders: building from tables fails before it reads them.
    private static readonly byte[] placeholderTable = [0, 1, 0, 0];

    [Fact]
    public void FontBuiltFromTablesMatchesTheFontFile()
    {
        var options = new PdfTestFontOptions { WithEmoji = true };
        var file = PdfTrueTypeFont.Parse(PdfTestFonts.Synthetic(options));
        var tables = PdfTestFonts.SyntheticTables(options);

        var built = PdfTrueTypeFont.FromTables(tag => tables.GetValueOrDefault(tag));

        Assert.Equal(file.PostScriptName, built.PostScriptName);
        Assert.Equal(file.UnitsPerEm, built.UnitsPerEm);
        Assert.Equal(file.GlyphCount, built.GlyphCount);
        Assert.Equal(file.Embedding, built.Embedding);
        Assert.True(built.TryGetGlyph(PdfTestFonts.Emoji, out var emoji));
        Assert.Equal(PdfTestFonts.EmojiGlyph, emoji);
        Assert.Equal(file.AdvanceWidth(PdfTestFonts.SquareGlyph), built.AdvanceWidth(PdfTestFonts.SquareGlyph));
        Assert.False(built.IsVariable);
    }

    [Fact]
    public void FontBuiltFromTablesCanBeEmbedded()
    {
        var tables = PdfTestFonts.SyntheticTables(new PdfTestFontOptions());
        var document = PdfTestDocuments.Create();
        var font = document.AddFont(PdfTrueTypeFont.FromTables(tag => tables.GetValueOrDefault(tag)));
        document.AddPage(100, 100).Canvas.DrawText(font.CreateRun("AB"), new PdfTextStyle(10, false, PdfFontSimulation.None), 0, 50);

        var file = PdfTestDocuments.SaveAndParse(document);
        var name = file.Dictionary(file.PageResources(0, "Font")["F1"]).NameOf("BaseFont")!;

        Assert.EndsWith("+Synthetic-Regular", name, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("CFF ")]
    [InlineData("CFF2")]
    public void PostScriptOutlinesAreRefused(string outlineTable)
    {
        var tables = PdfTestFonts.SyntheticTables(new PdfTestFontOptions());
        tables[outlineTable] = placeholderTable;

        var exception = Assert.Throws<PdfFontFormatException>(() => PdfTrueTypeFont.FromTables(tag => tables.GetValueOrDefault(tag)));
        Assert.Contains("CFF", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void MissingRequiredTableIsNamed()
    {
        var tables = PdfTestFonts.SyntheticTables(new PdfTestFontOptions { OmittedTable = "glyf" });

        var exception = Assert.Throws<PdfFontFormatException>(() => PdfTrueTypeFont.FromTables(tag => tables.GetValueOrDefault(tag)));
        Assert.Contains("'glyf'", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void VariationsTableMarksAVariableFont()
    {
        var tables = PdfTestFonts.SyntheticTables(new PdfTestFontOptions());
        tables["fvar"] = placeholderTable;

        Assert.True(PdfTrueTypeFont.FromTables(tag => tables.GetValueOrDefault(tag)).IsVariable);
    }

    [Fact]
    public void EmbeddingPermissionHintingAndVariationTablesAreAskedFor()
    {
        var tables = PdfTestFonts.SyntheticTables(new PdfTestFontOptions());
        var asked = new List<string>();

        PdfTrueTypeFont.FromTables(tag =>
        {
            asked.Add(tag);
            return tables.GetValueOrDefault(tag);
        });

        Assert.Contains("OS/2", asked);
        Assert.Contains("fpgm", asked);
        Assert.Contains("fvar", asked);
    }
}
