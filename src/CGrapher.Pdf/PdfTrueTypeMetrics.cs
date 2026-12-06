namespace CGrapher.Pdf;

/// <summary>Font-wide metrics a PDF font descriptor and underlines need, in font units, from hhea, post and OS/2.</summary>
internal sealed record PdfTrueTypeMetrics(
    int Ascent,
    int Descent,
    int CapHeight,
    double ItalicAngle,
    int UnderlinePosition,
    int UnderlineThickness,
    bool IsFixedPitch,
    int WeightClass,
    bool IsSerif,
    bool IsItalic)
{
    private const int NormalWeight = 400;
    private const double FixedScale = 65536;
    private const ushort MacItalic = 0x0002;
    private const ushort SelectionItalic = 0x0001;
    private const int CapHeightVersion = 2;
    private const int CapHeightEnd = 90;
    private const int GlyphTopOffset = 8;
    private const char CapitalH = 'H';

    // IBM font class ids of serif families: old style, transitional, modern, clarendon, slab and freeform serifs.
    private static readonly int[] serifClasses = [1, 2, 3, 4, 5, 7];

    public static PdfTrueTypeMetrics Read(PdfTrueTypeFont font, ushort macStyle)
    {
        var hhea = new PdfTrueTypeData(font.Table(PdfTrueTypeFont.HorizontalHeader), PdfTrueTypeFont.HorizontalHeader);
        var post = new PdfTrueTypeData(font.Table(PdfTrueTypeFont.PostScript), PdfTrueTypeFont.PostScript);
        var ascent = hhea.Int16(4);
        var italicAngle = post.Int32(4) / FixedScale;
        var weight = NormalWeight;
        var serif = false;
        var italic = (macStyle & MacItalic) != 0 || italicAngle != 0;
        var capHeight = 0;
        if (font.HasTable(PdfTrueTypeFont.Os2))
        {
            var os2 = new PdfTrueTypeData(font.Table(PdfTrueTypeFont.Os2), PdfTrueTypeFont.Os2);
            weight = os2.UInt16(4);
            serif = serifClasses.Contains(os2.UInt16(30) >> 8);
            italic |= (os2.UInt16(62) & SelectionItalic) != 0;
            capHeight = os2.UInt16(0) >= CapHeightVersion && os2.Length >= CapHeightEnd ? os2.Int16(88) : 0;
        }

        return new PdfTrueTypeMetrics(
            ascent,
            hhea.Int16(6),
            capHeight > 0 ? capHeight : CapHeightFromGlyph(font, ascent),
            italicAngle,
            post.Int16(8),
            post.Int16(10),
            post.UInt32(12) != 0,
            weight,
            serif,
            italic);
    }

    // Fonts without an OS/2 cap height still have the top of their capital H.
    private static int CapHeightFromGlyph(PdfTrueTypeFont font, int ascent)
    {
        if (!font.TryGetGlyph(CapitalH, out var glyph))
        {
            return ascent;
        }

        var outline = font.GlyphData(glyph);
        return outline.IsEmpty ? ascent : new PdfTrueTypeData(outline, PdfTrueTypeFont.Glyphs).Int16(GlyphTopOffset);
    }
}
