using System.Text;

namespace CGrapher.Pdf;

/// <summary>Builds the ToUnicode CMap that maps each two-byte glyph code back to its text, so viewers can copy and search it.</summary>
internal static class PdfToUnicodeCMap
{
    /// <summary>Most entries one bfchar block may hold.</summary>
    private const int BlockSize = 100;

    private const char LineBreak = '\n';
    private const string BlockStart = " beginbfchar";
    private const string BlockEnd = "endbfchar";
    private const int GlyphBytes = 2;

    // Lines are joined with line feeds here rather than taken from a multi-line literal, so the output never depends on the source file's line endings.
    private static readonly string header = string.Join(
        LineBreak,
        "/CIDInit /ProcSet findresource begin",
        "12 dict begin",
        "begincmap",
        "/CIDSystemInfo << /Registry (Adobe) /Ordering (UCS) /Supplement 0 >> def",
        "/CMapName /Adobe-Identity-UCS def",
        "/CMapType 2 def",
        "1 begincodespacerange",
        "<0000> <FFFF>",
        "endcodespacerange",
        string.Empty);

    private static readonly string footer = string.Join(
        LineBreak,
        "endcmap",
        "CMapName currentdict /CMap defineresource pop",
        "end",
        "end",
        string.Empty);

    /// <summary>The CMap program for the glyphs and their text, in glyph order; text beyond the BMP is written as a UTF-16 surrogate pair.</summary>
    public static byte[] Build(IReadOnlyDictionary<ushort, string> glyphText)
    {
        var writer = new PdfByteWriter();
        writer.Ascii(header);
        var entries = glyphText.OrderBy(pair => pair.Key).ToList();
        var code = new byte[GlyphBytes];
        foreach (var block in entries.Chunk(BlockSize))
        {
            writer.Integer(block.Length).Ascii(BlockStart).NewLine();
            foreach (var (glyph, text) in block)
            {
                code[0] = (byte)(glyph >> 8);
                code[1] = (byte)glyph;
                writer.HexString(code).Space().HexString(Encoding.BigEndianUnicode.GetBytes(text)).NewLine();
            }

            writer.Ascii(BlockEnd).NewLine();
        }

        return writer.Ascii(footer).ToArray();
    }
}
