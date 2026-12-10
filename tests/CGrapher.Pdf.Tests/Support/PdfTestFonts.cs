using System.Text;

namespace CGrapher.Pdf.Tests.Support;

/// <summary>Options of a synthetic font: its fsType, whether it maps a character beyond the BMP, and a table to leave out.</summary>
internal sealed record PdfTestFontOptions
{
    public ushort FsType { get; init; }

    public bool WithEmoji { get; init; }

    public string? OmittedTable { get; init; }
}

/// <summary>Fonts for tests: the system's Segoe UI, and tiny synthetic TrueType fonts built byte by byte.</summary>
/// <remarks>Synthetic glyphs: 0 .notdef (empty), 1 'A' (a square), 2 'B' (composite of glyph 1), 3 U+1F600 when asked for (a square).</remarks>
internal static class PdfTestFonts
{
    public const string SegoeUiPath = @"C:\Windows\Fonts\segoeui.ttf";
    public const int SyntheticUnitsPerEm = 1000;
    public const int SyntheticAdvance = 600;
    public const int Emoji = 0x1F600;
    public const ushort SquareGlyph = 1;
    public const ushort CompositeGlyph = 2;
    public const ushort EmojiGlyph = 3;
    public const int UnderlinePosition = -100;
    public const int UnderlineThickness = 50;

    private const int Os2Length = 96;
    private const int CapHeight = 700;

    private static readonly Lazy<byte[]> segoeUi = new(() => File.ReadAllBytes(SegoeUiPath));

    public static byte[] SegoeUiBytes => segoeUi.Value;

    public static PdfTrueTypeFont SegoeUi() => PdfTrueTypeFont.Parse(SegoeUiBytes);

    public static byte[] Synthetic(PdfTestFontOptions options)
    {
        var builder = new PdfSfntBuilder();
        foreach (var (tag, table) in SyntheticTables(options))
        {
            builder.Add(tag, table);
        }

        return builder.Build();
    }

    /// <summary>The synthetic font's tables by tag, as a font face hands them out, without the omitted one.</summary>
    public static Dictionary<string, byte[]> SyntheticTables(PdfTestFontOptions options)
    {
        var glyphCount = options.WithEmoji ? 4 : 3;
        var (glyf, loca) = Glyphs(glyphCount);
        var characters = new Dictionary<int, ushort> { ['A'] = SquareGlyph, ['B'] = CompositeGlyph };
        if (options.WithEmoji)
        {
            characters[Emoji] = EmojiGlyph;
        }

        var tables = new Dictionary<string, byte[]>
        {
            ["head"] = Head(),
            ["hhea"] = HorizontalHeader(glyphCount),
            ["maxp"] = MaximumProfile(glyphCount),
            ["hmtx"] = HorizontalMetrics(glyphCount),
            ["loca"] = loca,
            ["glyf"] = glyf,
            ["cmap"] = PdfTrueTypeCmapWriter.Build(characters),
            ["name"] = Names(),
            ["post"] = PostScript(),
            ["OS/2"] = Os2(options.FsType),
        };
        if (options.OmittedTable is { } omitted)
        {
            tables.Remove(omitted);
        }

        return tables;
    }

    private static (byte[] Glyf, byte[] Loca) Glyphs(int glyphCount)
    {
        var glyf = new PdfBigEndianBuffer();
        var offsets = new List<int> { 0 };
        offsets.Add(glyf.Length);
        Square(glyf);
        offsets.Add(glyf.Length);
        Composite(glyf);
        offsets.Add(glyf.Length);
        if (glyphCount > 3)
        {
            Square(glyf);
            offsets.Add(glyf.Length);
        }

        var loca = new PdfBigEndianBuffer();
        offsets.ForEach(offset => loca.UInt16(offset / 2));
        return (glyf.ToArray(), loca.ToArray());
    }

    // One contour of four on-curve points with 16-bit coordinate deltas.
    private static void Square(PdfBigEndianBuffer glyf)
    {
        glyf.Int16(1).Int16(0).Int16(0).Int16(500).Int16(700);
        glyf.UInt16(3).UInt16(0);
        glyf.Bytes([1, 1, 1, 1]);
        glyf.Int16(0).Int16(500).Int16(0).Int16(-500);
        glyf.Int16(0).Int16(0).Int16(700).Int16(0);
        glyf.PadToWord();
    }

    // Glyph 1 at offset (0, 0), with word arguments that are x/y offsets.
    private static void Composite(PdfBigEndianBuffer glyf)
    {
        glyf.Int16(-1).Int16(0).Int16(0).Int16(500).Int16(700);
        glyf.UInt16(0x0003).UInt16(SquareGlyph).Int16(0).Int16(0);
        glyf.PadToWord();
    }

    private static byte[] Head() => new PdfBigEndianBuffer()
        .UInt32(0x00010000).UInt32(0x00010000).UInt32(0).UInt32(0x5F0F3CF5)
        .UInt16(0x000B).UInt16(SyntheticUnitsPerEm)
        .Bytes(new byte[16])
        .Int16(0).Int16(-200).Int16(600).Int16(800)
        .UInt16(0).UInt16(8).Int16(2).Int16(0).Int16(0)
        .ToArray();

    private static byte[] HorizontalHeader(int glyphCount) => new PdfBigEndianBuffer()
        .UInt32(0x00010000).Int16(800).Int16(-200).Int16(0).UInt16(SyntheticAdvance)
        .Int16(0).Int16(0).Int16(600).Int16(1).Int16(0).Int16(0)
        .Bytes(new byte[8]).Int16(0).UInt16(glyphCount)
        .ToArray();

    private static byte[] MaximumProfile(int glyphCount) => new PdfBigEndianBuffer()
        .UInt32(0x00010000).UInt16(glyphCount)
        .UInt16(4).UInt16(1).UInt16(4).UInt16(1).UInt16(2)
        .Bytes(new byte[12]).UInt16(1).UInt16(1)
        .ToArray();

    private static byte[] HorizontalMetrics(int glyphCount)
    {
        var hmtx = new PdfBigEndianBuffer();
        for (var i = 0; i < glyphCount; i++)
        {
            hmtx.UInt16(SyntheticAdvance).Int16(0);
        }

        return hmtx.ToArray();
    }

    private static byte[] Names()
    {
        var family = Encoding.BigEndianUnicode.GetBytes("Synthetic");
        var postScript = Encoding.BigEndianUnicode.GetBytes("Synthetic-Regular");
        return new PdfBigEndianBuffer()
            .UInt16(0).UInt16(2).UInt16(6 + (2 * 12))
            .UInt16(3).UInt16(1).UInt16(0x0409).UInt16(1).UInt16(family.Length).UInt16(0)
            .UInt16(3).UInt16(1).UInt16(0x0409).UInt16(6).UInt16(postScript.Length).UInt16(family.Length)
            .Bytes(family).Bytes(postScript)
            .ToArray();
    }

    private static byte[] PostScript() => new PdfBigEndianBuffer()
        .UInt32(0x00030000).UInt32(0).Int16(UnderlinePosition).Int16(UnderlineThickness)
        .Bytes(new byte[20])
        .ToArray();

    private static byte[] Os2(ushort fsType)
    {
        var os2 = new byte[Os2Length];
        var head = new PdfBigEndianBuffer().UInt16(4).Int16(SyntheticAdvance).UInt16(400).UInt16(5).UInt16(fsType).ToArray();
        head.CopyTo(os2, 0);
        new PdfBigEndianBuffer().Int16(CapHeight).ToArray().CopyTo(os2, 88);
        return os2;
    }
}
