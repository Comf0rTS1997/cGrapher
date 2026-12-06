namespace CGrapher.Pdf;

/// <summary>Unicode to glyph mapping from a font's best cmap subtable in format 4 (BMP) or 12 (full Unicode), looked up by binary search.</summary>
internal sealed class PdfTrueTypeCmap
{
    private const string Tag = "cmap";
    private const int SegmentMapping = 4;
    private const int SegmentedCoverage = 12;
    private const int RecordsStart = 4;
    private const int RecordLength = 8;
    private const int Format4Header = 14;
    private const int Format12Header = 16;
    private const int GroupLength = 12;
    private const int MaxBmp = 0xFFFF;
    private const int GlyphMask = 0xFFFF;
    private const int WindowsPlatform = 3;
    private const int SymbolEncoding = 0;

    // Symbol fonts map their characters into the private use area from U+F000.
    private const int SymbolBase = 0xF000;
    private const int SymbolRange = 0xFF;

    // Preferred subtables: platform, encoding and format, best first; (3, 0) is the Windows symbol encoding.
    private static readonly (int Platform, int Encoding, int Format)[] preferences =
    [
        (3, 10, SegmentedCoverage),
        (0, 6, SegmentedCoverage),
        (0, 4, SegmentedCoverage),
        (3, 1, SegmentMapping),
        (0, 3, SegmentMapping),
        (0, 2, SegmentMapping),
        (0, 1, SegmentMapping),
        (0, 0, SegmentMapping),
        (3, 0, SegmentMapping),
    ];

    private readonly byte[] subtable;
    private readonly int format;
    private readonly int glyphCount;
    private readonly uint[] starts;
    private readonly uint[] ends;
    private readonly int[] deltas;
    private readonly int[] rangeOffsets;

    private PdfTrueTypeCmap(byte[] subtable, int format, int glyphCount, bool isSymbol, int segments)
    {
        this.subtable = subtable;
        this.format = format;
        this.glyphCount = glyphCount;
        IsSymbol = isSymbol;
        starts = new uint[segments];
        ends = new uint[segments];
        deltas = new int[segments];
        rangeOffsets = new int[segments];
    }

    /// <summary>Gets whether the mapping is the Windows symbol encoding, whose codes sit at U+F000 and up.</summary>
    public bool IsSymbol { get; }

    public static PdfTrueTypeCmap Read(ReadOnlySpan<byte> table, int glyphCount)
    {
        var data = new PdfTrueTypeData(table, Tag);
        var count = data.UInt16(2);
        foreach (var (platform, encoding, wanted) in preferences)
        {
            for (var i = 0; i < count; i++)
            {
                var record = RecordsStart + (i * RecordLength);
                if (data.UInt16(record) != platform || data.UInt16(record + 2) != encoding)
                {
                    continue;
                }

                var offset = (int)data.UInt32(record + 4);
                if (data.UInt16(offset) != wanted)
                {
                    continue;
                }

                var symbol = platform == WindowsPlatform && encoding == SymbolEncoding;
                return wanted == SegmentMapping ? ReadFormat4(data, offset, glyphCount, symbol) : ReadFormat12(data, offset, glyphCount);
            }
        }

        throw new PdfFontFormatException("The font has no Unicode cmap subtable in format 4 or 12.");
    }

    /// <summary>Glyph of the code point, or false when the font has none (glyph 0 counts as none).</summary>
    public bool TryGetGlyph(int codePoint, out ushort glyph)
    {
        glyph = Lookup(codePoint);
        if (glyph == 0 && IsSymbol && codePoint <= SymbolRange)
        {
            glyph = Lookup(SymbolBase + codePoint);
        }

        return glyph != 0;
    }

    private static PdfTrueTypeCmap ReadFormat4(PdfTrueTypeData data, int offset, int glyphCount, bool symbol)
    {
        var length = data.UInt16(offset + 2);
        var bytes = data.Slice(offset, length);
        var table = new PdfTrueTypeData(bytes, Tag);
        var segments = table.UInt16(6) / 2;
        table.Require(Format4Header, (segments * 8) + 2);
        var cmap = new PdfTrueTypeCmap(bytes.ToArray(), SegmentMapping, glyphCount, symbol, segments);
        var endsAt = Format4Header;
        var startsAt = endsAt + (segments * 2) + 2;
        var deltasAt = startsAt + (segments * 2);
        var rangesAt = deltasAt + (segments * 2);
        for (var i = 0; i < segments; i++)
        {
            cmap.ends[i] = table.UInt16(endsAt + (2 * i));
            cmap.starts[i] = table.UInt16(startsAt + (2 * i));
            cmap.deltas[i] = table.Int16(deltasAt + (2 * i));
            var rangeOffset = table.UInt16(rangesAt + (2 * i));

            // A range offset counts from its own position; keep it absolute within the subtable.
            cmap.rangeOffsets[i] = rangeOffset == 0 ? 0 : rangesAt + (2 * i) + rangeOffset;
        }

        return cmap;
    }

    private static PdfTrueTypeCmap ReadFormat12(PdfTrueTypeData data, int offset, int glyphCount)
    {
        var length = (int)data.UInt32(offset + 4);
        var table = new PdfTrueTypeData(data.Slice(offset, length), Tag);
        var groups = (int)table.UInt32(12);
        table.Require(Format12Header, groups * GroupLength);
        var cmap = new PdfTrueTypeCmap([], SegmentedCoverage, glyphCount, false, groups);
        for (var i = 0; i < groups; i++)
        {
            var group = Format12Header + (i * GroupLength);
            cmap.starts[i] = table.UInt32(group);
            cmap.ends[i] = table.UInt32(group + 4);
            cmap.deltas[i] = (int)table.UInt32(group + 8);
        }

        return cmap;
    }

    private ushort Lookup(int codePoint)
    {
        if (codePoint < 0 || (format == SegmentMapping && codePoint > MaxBmp))
        {
            return 0;
        }

        var segment = FindSegment((uint)codePoint);
        if (segment < 0)
        {
            return 0;
        }

        var glyph = format == SegmentMapping ? Format4Glyph(segment, codePoint) : deltas[segment] + (codePoint - (int)starts[segment]);
        if (glyph >= glyphCount)
        {
            throw new PdfFontFormatException($"The font's cmap maps U+{codePoint:X4} to glyph {glyph}, but the font has only {glyphCount} glyphs.");
        }

        return (ushort)glyph;
    }

    private int Format4Glyph(int segment, int codePoint)
    {
        if (rangeOffsets[segment] == 0)
        {
            return (codePoint + deltas[segment]) & GlyphMask;
        }

        var data = new PdfTrueTypeData(subtable, Tag);
        var glyph = data.UInt16(rangeOffsets[segment] + (2 * (codePoint - (int)starts[segment])));
        return glyph == 0 ? 0 : (glyph + deltas[segment]) & GlyphMask;
    }

    // Segments are sorted by end code; the first whose end is not below the code point holds it, if it starts at or before it.
    private int FindSegment(uint codePoint)
    {
        var (low, high) = (0, ends.Length - 1);
        while (low < high)
        {
            var middle = (low + high) / 2;
            if (ends[middle] < codePoint)
            {
                low = middle + 1;
            }
            else
            {
                high = middle;
            }
        }

        return ends.Length > 0 && ends[low] >= codePoint && starts[low] <= codePoint ? low : -1;
    }
}
