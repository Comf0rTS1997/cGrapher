using CGrapher.Pdf.Tests.Support;

namespace CGrapher.Pdf.Tests;

public sealed class PdfFontEmbeddingTests
{
    [Theory]
    [InlineData(0x0000, PdfFontEmbedding.Subset)]
    [InlineData(0x0008, PdfFontEmbedding.Subset)]
    [InlineData(0x0004, PdfFontEmbedding.Subset)]
    [InlineData(0x0002, PdfFontEmbedding.Restricted)]
    [InlineData(0x000A, PdfFontEmbedding.Subset)]
    [InlineData(0x0006, PdfFontEmbedding.Subset)]
    [InlineData(0x0100, PdfFontEmbedding.FullFontOnly)]
    [InlineData(0x0108, PdfFontEmbedding.FullFontOnly)]
    [InlineData(0x0200, PdfFontEmbedding.BitmapOnly)]
    [InlineData(0x0302, PdfFontEmbedding.Restricted)]
    public void FsTypeDecidesTheEmbedding(int fsType, PdfFontEmbedding expected)
    {
        var font = PdfTrueTypeFont.Parse(PdfTestFonts.Synthetic(new PdfTestFontOptions { FsType = (ushort)fsType }));

        Assert.Equal(expected, font.Embedding);
    }

    [Theory]
    [InlineData(0x0002)]
    [InlineData(0x0200)]
    public void FontsThatForbidEmbeddingAreRefused(int fsType)
    {
        var font = PdfTrueTypeFont.Parse(PdfTestFonts.Synthetic(new PdfTestFontOptions { FsType = (ushort)fsType }));

        var exception = Assert.Throws<PdfFontEmbeddingException>(() => PdfTestDocuments.Create().AddFont(font));
        Assert.Contains("Synthetic-Regular", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void NoSubsettingEmbedsTheWholeFontUnderItsOwnName()
    {
        var bytes = PdfTestFonts.Synthetic(new PdfTestFontOptions { FsType = 0x0100 });
        var document = PdfTestDocuments.Create();
        var font = document.AddFont(PdfTrueTypeFont.Parse(bytes));
        document.AddPage(100, 100).Canvas.DrawText(font.CreateRun("A"), new PdfTextStyle(10, false, PdfFontSimulation.None), 0, 50);

        var file = PdfTestDocuments.SaveAndParse(document);
        var type0 = file.Dictionary(file.PageResources(0, "Font")["F1"]);

        Assert.Equal(bytes, PdfTrueTypeSubsetTests.SubsetOf(file));
        Assert.Equal("Synthetic-Regular", type0.NameOf("BaseFont"));
    }

    [Fact]
    public void SubsetFontNameCarriesASixLetterTag()
    {
        var document = PdfTestDocuments.Create();
        var font = document.AddFont(PdfTrueTypeFont.Parse(PdfTestFonts.Synthetic(new PdfTestFontOptions())));
        document.AddPage(100, 100).Canvas.DrawText(font.CreateRun("A"), new PdfTextStyle(10, false, PdfFontSimulation.None), 0, 50);

        var file = PdfTestDocuments.SaveAndParse(document);
        var name = file.Dictionary(file.PageResources(0, "Font")["F1"]).NameOf("BaseFont")!;

        Assert.Matches("^[A-Z]{6}\\+Synthetic-Regular$", name);
    }

    [Fact]
    public void CffFontsAreRejectedWithAReason()
    {
        var bytes = new byte[64];
        "OTTO"u8.CopyTo(bytes);

        var exception = Assert.Throws<PdfFontFormatException>(() => PdfTrueTypeFont.Parse(bytes));
        Assert.Contains("CFF", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void FontsMissingARequiredTableAreRejected()
    {
        var bytes = PdfTestFonts.Synthetic(new PdfTestFontOptions { OmittedTable = "post" });

        var exception = Assert.Throws<PdfFontFormatException>(() => PdfTrueTypeFont.Parse(bytes));
        Assert.Contains("'post'", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void FontsWithoutOs2MayBeEmbedded()
    {
        var font = PdfTrueTypeFont.Parse(PdfTestFonts.Synthetic(new PdfTestFontOptions { OmittedTable = "OS/2" }));

        Assert.Equal(PdfFontEmbedding.Subset, font.Embedding);
    }

    [Fact]
    public void TruncatedFontsAreRejected()
    {
        var bytes = PdfTestFonts.SegoeUiBytes.AsSpan(0, 4096).ToArray();

        Assert.Throws<PdfFontFormatException>(() => PdfTrueTypeFont.Parse(bytes));
        Assert.Throws<PdfFontFormatException>(() => PdfTrueTypeFont.Parse(new byte[] { 0, 1, 0, 0 }));
    }

    [Fact]
    public void CorruptGlyphOffsetsAreRejected()
    {
        var bytes = PdfTestFonts.Synthetic(new PdfTestFontOptions());
        var loca = FindTable(bytes, "loca");
        bytes[loca + 3] = 0xFF;

        var exception = Assert.Throws<PdfFontFormatException>(() => PdfTrueTypeFont.Parse(bytes));
        Assert.Contains("'loca'", exception.Message, StringComparison.Ordinal);
    }

    private static int FindTable(byte[] font, string tag)
    {
        var count = (font[4] << 8) | font[5];
        for (var i = 0; i < count; i++)
        {
            var record = 12 + (i * 16);
            if (System.Text.Encoding.ASCII.GetString(font, record, 4) == tag)
            {
                return (font[record + 8] << 24) | (font[record + 9] << 16) | (font[record + 10] << 8) | font[record + 11];
            }
        }

        throw new InvalidOperationException($"No '{tag}' table.");
    }
}
