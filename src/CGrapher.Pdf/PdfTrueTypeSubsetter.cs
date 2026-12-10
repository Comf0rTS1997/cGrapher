using System.Buffers.Binary;

namespace CGrapher.Pdf;

/// <summary>Builds a TrueType subset holding only the given glyphs under their original ids, so a CIDToGIDMap of /Identity stays valid.</summary>
/// <remarks>Glyphs past the highest kept id are dropped; unused ids below it stay as empty glyphs with zero metrics.</remarks>
internal static class PdfTrueTypeSubsetter
{
    private const int MaxShortOffset = 0x1FFFE;
    private const int ShortOffsetScale = 2;
    private const int LocationFormatOffset = 50;
    private const int MetricCountOffset = 34;
    private const int GlyphCountOffset = 4;
    private const int PostHeaderLength = 32;
    private const uint PostVersion3 = 0x00030000;
    private const string ControlValues = "cvt ";
    private const string FontProgram = "fpgm";
    private const string ControlProgram = "prep";
    private const string GridFitting = "gasp";

    // Hinting programs and rendering tables carry over unchanged; OS/2 keeps the embedding permissions with the subset.
    private static readonly string[] copiedTables = [ControlValues, FontProgram, ControlProgram, GridFitting, PdfTrueTypeFont.Os2];

    /// <summary>Optional tables a subset carries over when the font has them.</summary>
    public static IReadOnlyList<string> CopiedTables => copiedTables;

    /// <summary>The subset; the glyphs must include every component of the composite glyphs among them.</summary>
    public static byte[] Subset(PdfTrueTypeFont font, IReadOnlySet<ushort> glyphs, IReadOnlyDictionary<int, ushort> characters)
    {
        ArgumentNullException.ThrowIfNull(font);
        ArgumentNullException.ThrowIfNull(glyphs);
        ArgumentNullException.ThrowIfNull(characters);
        var kept = new HashSet<ushort>(glyphs) { 0 };
        var count = kept.Max() + 1;
        var (outlines, locations, longOffsets) = BuildGlyphs(font, kept, count);
        var builder = new PdfSfntBuilder();
        builder.Add(PdfTrueTypeFont.Glyphs, outlines);
        builder.Add(PdfTrueTypeFont.Locations, locations);
        builder.Add(PdfTrueTypeFont.Head, Patched(font, PdfTrueTypeFont.Head, LocationFormatOffset, longOffsets ? 1 : 0));
        builder.Add(PdfTrueTypeFont.HorizontalHeader, Patched(font, PdfTrueTypeFont.HorizontalHeader, MetricCountOffset, count));
        builder.Add(PdfTrueTypeFont.MaximumProfile, Patched(font, PdfTrueTypeFont.MaximumProfile, GlyphCountOffset, count));
        builder.Add(PdfTrueTypeFont.HorizontalMetrics, HorizontalMetrics(font, kept, count));
        builder.Add(PdfTrueTypeFont.CharacterMap, PdfTrueTypeCmapWriter.Build(characters));
        builder.Add(PdfTrueTypeFont.Names, PdfTrueTypeNames.Trim(font.Table(PdfTrueTypeFont.Names)));
        builder.Add(PdfTrueTypeFont.PostScript, PostScript(font.Table(PdfTrueTypeFont.PostScript)));
        foreach (var tag in copiedTables.Where(font.HasTable))
        {
            builder.Add(tag, font.Table(tag).ToArray());
        }

        return builder.Build();
    }

    private static (byte[] Outlines, byte[] Locations, bool LongOffsets) BuildGlyphs(PdfTrueTypeFont font, HashSet<ushort> kept, int count)
    {
        var outlines = new PdfBigEndianBuffer();
        var offsets = new int[count + 1];
        for (var glyph = 0; glyph < count; glyph++)
        {
            offsets[glyph] = outlines.Length;
            if (kept.Contains((ushort)glyph))
            {
                outlines.Bytes(font.GlyphData((ushort)glyph)).PadToWord();
            }
        }

        offsets[count] = outlines.Length;
        var longOffsets = offsets[count] > MaxShortOffset;
        var locations = new PdfBigEndianBuffer();
        foreach (var offset in offsets)
        {
            if (longOffsets)
            {
                locations.UInt32((uint)offset);
            }
            else
            {
                locations.UInt16(offset / ShortOffsetScale);
            }
        }

        return (outlines.ToArray(), locations.ToArray(), longOffsets);
    }

    // Every glyph gets a full metric; dropped glyphs get zeros, which compress to almost nothing.
    private static byte[] HorizontalMetrics(PdfTrueTypeFont font, HashSet<ushort> kept, int count)
    {
        var output = new PdfBigEndianBuffer();
        for (var glyph = 0; glyph < count; glyph++)
        {
            var id = (ushort)glyph;
            if (kept.Contains(id))
            {
                output.UInt16(font.AdvanceWidth(id)).Int16(font.LeftSideBearing(id));
            }
            else
            {
                output.UInt16(0).Int16(0);
            }
        }

        return output.ToArray();
    }

    // Version 3 keeps the header (italic angle, underline, pitch) without glyph names.
    private static byte[] PostScript(ReadOnlySpan<byte> table)
    {
        var header = new PdfTrueTypeData(table, PdfTrueTypeFont.PostScript).Slice(0, PostHeaderLength).ToArray();
        BinaryPrimitives.WriteUInt32BigEndian(header, PostVersion3);
        return header;
    }

    private static byte[] Patched(PdfTrueTypeFont font, string tag, int offset, int value)
    {
        var copy = font.Table(tag).ToArray();
        new PdfTrueTypeData(copy, tag).Require(offset, sizeof(ushort));
        BinaryPrimitives.WriteUInt16BigEndian(copy.AsSpan(offset), checked((ushort)value));
        return copy;
    }
}
