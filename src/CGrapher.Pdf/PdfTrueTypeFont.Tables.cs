namespace CGrapher.Pdf;

/// <summary>Readers of the head, hmtx, loca and glyf tables.</summary>
public sealed partial class PdfTrueTypeFont
{
    private const uint HeadMagic = 0x5F0F3CF5;
    private const int MinUnitsPerEm = 16;
    private const int MaxUnitsPerEm = 16384;
    private const int MetricLength = 4;
    private const int GlyphHeaderLength = 10;
    private const int ShortOffsetScale = 2;
    private const ushort ArgumentsAreWords = 0x0001;
    private const ushort HasScale = 0x0008;
    private const ushort MoreComponents = 0x0020;
    private const ushort HasXAndYScale = 0x0040;
    private const ushort HasTwoByTwo = 0x0080;

    /// <summary>Glyphs a composite glyph is built from; empty for simple and empty glyphs.</summary>
    internal IReadOnlyList<ushort> ComponentsOf(ushort glyph)
    {
        var bytes = GlyphData(glyph);
        if (bytes.IsEmpty)
        {
            return [];
        }

        var outline = new PdfTrueTypeData(bytes, Glyphs);
        if (outline.Int16(0) >= 0)
        {
            return [];
        }

        var components = new List<ushort>();
        var at = GlyphHeaderLength;
        ushort flags;
        do
        {
            flags = outline.UInt16(at);
            var component = outline.UInt16(at + 2);
            if (component >= GlyphCount)
            {
                throw new PdfFontFormatException($"Glyph {glyph} is built from glyph {component}, which the font does not have.");
            }

            components.Add(component);
            at += 4 + ((flags & ArgumentsAreWords) != 0 ? 4 : 2) + TransformLength(flags);
        }
        while ((flags & MoreComponents) != 0);

        return components;
    }

    private static int TransformLength(ushort flags)
    {
        if ((flags & HasScale) != 0)
        {
            return 2;
        }

        if ((flags & HasXAndYScale) != 0)
        {
            return 4;
        }

        return (flags & HasTwoByTwo) != 0 ? 8 : 0;
    }

    private static HeadTable ReadHead(ReadOnlySpan<byte> table)
    {
        var head = new PdfTrueTypeData(table, Head);
        if (head.UInt32(12) != HeadMagic)
        {
            throw new PdfFontFormatException("The font's 'head' table has the wrong magic number.");
        }

        var unitsPerEm = head.UInt16(18);
        if (unitsPerEm is < MinUnitsPerEm or > MaxUnitsPerEm)
        {
            throw new PdfFontFormatException($"The font has {unitsPerEm} units per em; TrueType allows 16 to 16384.");
        }

        var locationFormat = head.Int16(50);
        if (locationFormat is not (0 or 1))
        {
            throw new PdfFontFormatException($"The font's 'head' table has an unknown location format {locationFormat}.");
        }

        var box = (head.Int16(36), head.Int16(38), head.Int16(40), head.Int16(42));
        return new HeadTable(unitsPerEm, box, head.UInt16(44), locationFormat == 1);
    }

    /// <summary>Left side bearing of the glyph in font units; glyphs past the last full metric keep theirs in a list of their own.</summary>
    internal int LeftSideBearing(ushort glyph)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(glyph, GlyphCount);
        var metrics = new PdfTrueTypeData(Table(HorizontalMetrics), HorizontalMetrics);
        return glyph < metricCount
            ? metrics.Int16((glyph * MetricLength) + sizeof(ushort))
            : metrics.Int16((metricCount * MetricLength) + ((glyph - metricCount) * sizeof(short)));
    }

    private int ReadMetricCount()
    {
        var count = new PdfTrueTypeData(Table(HorizontalHeader), HorizontalHeader).UInt16(34);
        return count == 0 || count > GlyphCount
            ? throw new PdfFontFormatException($"The font's 'hhea' table lists {count} horizontal metrics for {GlyphCount} glyphs.")
            : count;
    }

    private ushort[] ReadAdvances(int count)
    {
        var metrics = new PdfTrueTypeData(Table(HorizontalMetrics), HorizontalMetrics);
        metrics.Require(0, count * MetricLength);
        var advances = new ushort[GlyphCount];
        for (var glyph = 0; glyph < GlyphCount; glyph++)
        {
            // Glyphs past the last full metric share its advance.
            advances[glyph] = metrics.UInt16(Math.Min(glyph, count - 1) * MetricLength);
        }

        return advances;
    }

    private int[] ReadGlyphOffsets(bool longOffsets)
    {
        var locations = new PdfTrueTypeData(Table(Locations), Locations);
        var glyphLength = Table(Glyphs).Length;
        var offsets = new int[GlyphCount + 1];
        for (var i = 0; i <= GlyphCount; i++)
        {
            offsets[i] = longOffsets ? (int)locations.UInt32(i * 4) : locations.UInt16(i * 2) * ShortOffsetScale;
            if (offsets[i] < 0 || offsets[i] > glyphLength || (i > 0 && offsets[i] < offsets[i - 1]))
            {
                throw new PdfFontFormatException($"The font's 'loca' table has an invalid offset for glyph {i}.");
            }
        }

        return offsets;
    }

    private readonly record struct HeadTable(int UnitsPerEm, (int XMin, int YMin, int XMax, int YMax) Box, ushort MacStyle, bool LongOffsets);
}
