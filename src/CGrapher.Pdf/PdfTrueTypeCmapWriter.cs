namespace CGrapher.Pdf;

/// <summary>Writes the cmap table of a subset: a Windows BMP subtable in format 4, plus a full-Unicode one in format 12 when characters lie beyond the BMP.</summary>
internal static class PdfTrueTypeCmapWriter
{
    private const int WindowsPlatform = 3;
    private const int UnicodeBmp = 1;
    private const int UnicodeFull = 10;
    private const int SegmentMapping = 4;
    private const int SegmentedCoverage = 12;
    private const int HeaderLength = 4;
    private const int RecordLength = 8;
    private const int Format4Header = 16;
    private const int SegmentLength = 8;
    private const int Format12Header = 16;
    private const int GroupLength = 12;
    private const int SegmentArrayEntry = 2;

    // Format 4 ends with a segment for U+FFFF, so mapped BMP characters stop one below it.
    private const int LastBmp = 0xFFFE;
    private const int EndMarker = 0xFFFF;
    private const int GlyphModulus = 0x10000;

    public static byte[] Build(IReadOnlyDictionary<int, ushort> characters)
    {
        var sorted = characters.OrderBy(pair => pair.Key).ToList();
        var bmp = Runs(sorted.Where(pair => pair.Key <= LastBmp));
        var format4 = Format4(bmp);
        var needsFull = sorted.Count > 0 && sorted[^1].Key > LastBmp;
        var format12 = needsFull ? Format12(Runs(sorted)) : null;
        var tableCount = needsFull ? 2 : 1;
        var offset = HeaderLength + (tableCount * RecordLength);
        var output = new PdfBigEndianBuffer().UInt16(0).UInt16(tableCount);
        output.UInt16(WindowsPlatform).UInt16(UnicodeBmp).UInt32((uint)offset);
        if (format12 is not null)
        {
            output.UInt16(WindowsPlatform).UInt16(UnicodeFull).UInt32((uint)(offset + format4.Length));
        }

        output.Bytes(format4);
        if (format12 is not null)
        {
            output.Bytes(format12);
        }

        return output.ToArray();
    }

    // Consecutive characters on consecutive glyphs form one run.
    private static List<Run> Runs(IEnumerable<KeyValuePair<int, ushort>> characters)
    {
        var runs = new List<Run>();
        foreach (var (codePoint, glyph) in characters)
        {
            if (runs.Count > 0 && runs[^1].End + 1 == codePoint && runs[^1].StartGlyph + (codePoint - runs[^1].Start) == glyph)
            {
                runs[^1] = runs[^1] with { End = codePoint };
                continue;
            }

            runs.Add(new Run(codePoint, codePoint, glyph));
        }

        return runs;
    }

    private static byte[] Format4(List<Run> runs)
    {
        var segments = new List<Run>(runs) { new(EndMarker, EndMarker, 0) };
        var count = segments.Count;
        var entrySelector = (int)Math.Log2(count);
        var searchRange = (1 << entrySelector) * SegmentArrayEntry;
        var output = new PdfBigEndianBuffer()
            .UInt16(SegmentMapping)
            .UInt16(Format4Header + (count * SegmentLength))
            .UInt16(0)
            .UInt16(count * SegmentArrayEntry)
            .UInt16(searchRange)
            .UInt16(entrySelector)
            .UInt16((count * SegmentArrayEntry) - searchRange);
        segments.ForEach(segment => output.UInt16(segment.End));
        output.UInt16(0);
        segments.ForEach(segment => output.UInt16(segment.Start));

        // The end marker maps to glyph 0 through a delta of 1, as the specification shows.
        segments.ForEach(segment => output.UInt16(segment.Start == EndMarker ? 1 : (segment.StartGlyph - segment.Start + GlyphModulus) % GlyphModulus));
        segments.ForEach(_ => output.UInt16(0));
        return output.ToArray();
    }

    private static byte[] Format12(List<Run> runs)
    {
        var output = new PdfBigEndianBuffer()
            .UInt16(SegmentedCoverage)
            .UInt16(0)
            .UInt32((uint)(Format12Header + (runs.Count * GroupLength)))
            .UInt32(0)
            .UInt32((uint)runs.Count);
        foreach (var run in runs)
        {
            output.UInt32((uint)run.Start).UInt32((uint)run.End).UInt32((uint)run.StartGlyph);
        }

        return output.ToArray();
    }

    private readonly record struct Run(int Start, int End, int StartGlyph);
}
