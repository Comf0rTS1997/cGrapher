using System.Buffers.Binary;
using System.Text;

namespace CGrapher.Pdf;

/// <summary>A parsed TrueType font program (glyf outlines): metrics, Unicode mapping, embedding permission and glyph data for subsetting; immutable and safe to share.</summary>
public sealed partial class PdfTrueTypeFont
{
    internal const string Head = "head";
    internal const string HorizontalHeader = "hhea";
    internal const string MaximumProfile = "maxp";
    internal const string HorizontalMetrics = "hmtx";
    internal const string Locations = "loca";
    internal const string Glyphs = "glyf";
    internal const string CharacterMap = "cmap";
    internal const string Names = "name";
    internal const string PostScript = "post";
    internal const string Os2 = "OS/2";
    internal const string Variations = "fvar";
    internal const string CompactFontFormat = "CFF ";
    internal const string CompactFontFormat2 = "CFF2";

    private const uint TrueTypeVersion = 0x00010000;
    private const uint AppleTrueTypeVersion = 0x74727565;
    private const uint CffVersion = 0x4F54544F;
    private const uint CollectionTag = 0x74746366;
    private const int DirectoryHeader = 12;
    private const int DirectoryRecord = 16;
    private const int TagLength = 4;
    private const string DirectoryName = "table directory";
    private const string NameDelimiters = "()<>[]{}/%";

    private const string PostScriptOutlinesMessage = "The font has PostScript (CFF) outlines; only TrueType (glyf) outlines can be embedded.";

    private static readonly string[] requiredTables = [Head, HorizontalHeader, MaximumProfile, HorizontalMetrics, Locations, Glyphs, CharacterMap, Names, PostScript];

    // The variations table is read only so IsVariable can tell that the glyf outlines are just the default instance.
    private static readonly string[] optionalTables = [.. PdfTrueTypeSubsetter.CopiedTables, Variations];

    private readonly ReadOnlyMemory<byte> data;
    private readonly Dictionary<string, TableRecord> tables;
    private readonly PdfTrueTypeCmap cmap;
    private readonly int metricCount;
    private readonly ushort[] advances;
    private readonly int[] glyphOffsets;

    private PdfTrueTypeFont(ReadOnlyMemory<byte> data)
    {
        this.data = data;
        tables = ReadDirectory(data.Span);
        var head = ReadHead(Table(Head));
        UnitsPerEm = head.UnitsPerEm;
        BoundingBox = head.Box;
        GlyphCount = new PdfTrueTypeData(Table(MaximumProfile), MaximumProfile).UInt16(4);
        if (GlyphCount == 0)
        {
            throw new PdfFontFormatException("The font has no glyphs.");
        }

        metricCount = ReadMetricCount();
        advances = ReadAdvances(metricCount);
        glyphOffsets = ReadGlyphOffsets(head.LongOffsets);
        cmap = PdfTrueTypeCmap.Read(Table(CharacterMap), GlyphCount);
        Metrics = PdfTrueTypeMetrics.Read(this, head.MacStyle);
        Embedding = HasTable(Os2) ? PdfFontEmbeddings.FromFsType(new PdfTrueTypeData(Table(Os2), Os2).UInt16(8)) : PdfFontEmbedding.Subset;
        PostScriptName = ReadPostScriptName();
        FamilyName = PdfTrueTypeNames.Find(Table(Names), PdfTrueTypeNames.FamilyId) ?? PostScriptName;
    }

    /// <summary>Gets the PostScript name, reduced to the characters a PDF font name may hold.</summary>
    public string PostScriptName { get; }

    public string FamilyName { get; }

    public int UnitsPerEm { get; }

    public int GlyphCount { get; }

    public PdfFontEmbedding Embedding { get; }

    /// <summary>Gets the font's bounding box in font units: left, bottom, right, top.</summary>
    public (int XMin, int YMin, int XMax, int YMax) BoundingBox { get; }

    /// <summary>Gets the underline's top edge in font units above the baseline (negative below), from the 'post' table.</summary>
    public int UnderlinePosition => Metrics.UnderlinePosition;

    public int UnderlineThickness => Metrics.UnderlineThickness;

    /// <summary>Gets whether the font is variable, whose glyf outlines and metrics only show its default instance.</summary>
    public bool IsVariable => HasTable(Variations);

    internal PdfTrueTypeMetrics Metrics { get; }

    internal bool IsSymbolic => cmap.IsSymbol;

    internal ReadOnlyMemory<byte> Data => data;

    /// <summary>Parses the font; throws <see cref="PdfFontFormatException"/> for data that is not a well-formed TrueType font with glyf outlines.</summary>
    public static PdfTrueTypeFont Parse(ReadOnlyMemory<byte> data) => new(data);

    /// <summary>Builds the font from its tables as a font face hands them out, null for a table it lacks; throws <see cref="PdfFontFormatException"/> as <see cref="Parse"/> does.</summary>
    public static PdfTrueTypeFont FromTables(Func<string, byte[]?> readTable)
    {
        ArgumentNullException.ThrowIfNull(readTable);
        if (readTable(CompactFontFormat) is not null || readTable(CompactFontFormat2) is not null)
        {
            throw new PdfFontFormatException(PostScriptOutlinesMessage);
        }

        var tables = new Dictionary<string, byte[]>(StringComparer.Ordinal);
        foreach (var tag in requiredTables.Concat(optionalTables))
        {
            if (readTable(tag) is { } table)
            {
                tables.Add(tag, table);
            }
        }

        var missing = requiredTables.FirstOrDefault(tag => !tables.ContainsKey(tag));
        if (missing is not null)
        {
            throw new PdfFontFormatException($"The font has no '{missing}' table.");
        }

        var builder = new PdfSfntBuilder();
        foreach (var (tag, table) in tables)
        {
            builder.Add(tag, table);
        }

        return Parse(builder.Build());
    }

    /// <summary>Glyph of a Unicode code point; false when the font has none.</summary>
    public bool TryGetGlyph(int codePoint, out ushort glyph) => cmap.TryGetGlyph(codePoint, out glyph);

    /// <summary>Advance width of the glyph in font units.</summary>
    public int AdvanceWidth(ushort glyph)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(glyph, GlyphCount);
        return advances[glyph];
    }

    internal bool HasTable(string tag) => tables.ContainsKey(tag);

    internal ReadOnlySpan<byte> Table(string tag)
    {
        return tables.TryGetValue(tag, out var record)
            ? data.Span.Slice(record.Offset, record.Length)
            : throw new PdfFontFormatException($"The font has no '{tag}' table.");
    }

    /// <summary>Outline data of the glyph; empty for glyphs without contours such as the space.</summary>
    internal ReadOnlySpan<byte> GlyphData(ushort glyph)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(glyph, GlyphCount);
        var start = glyphOffsets[glyph];
        return Table(Glyphs)[start..glyphOffsets[glyph + 1]];
    }

    private static Dictionary<string, TableRecord> ReadDirectory(ReadOnlySpan<byte> font)
    {
        if (font.Length < DirectoryHeader)
        {
            throw new PdfFontFormatException("The data is too short to be a font.");
        }

        var version = BinaryPrimitives.ReadUInt32BigEndian(font);
        if (version is CffVersion)
        {
            throw new PdfFontFormatException(PostScriptOutlinesMessage);
        }

        if (version is CollectionTag)
        {
            throw new PdfFontFormatException("The data is a font collection; pass a single font.");
        }

        if (version is not (TrueTypeVersion or AppleTrueTypeVersion))
        {
            throw new PdfFontFormatException($"The data is not a TrueType font (version 0x{version:X8}).");
        }

        var directory = new PdfTrueTypeData(font, DirectoryName);
        var count = directory.UInt16(4);
        var tables = new Dictionary<string, TableRecord>(StringComparer.Ordinal);
        for (var i = 0; i < count; i++)
        {
            var at = DirectoryHeader + (i * DirectoryRecord);
            var tag = Encoding.ASCII.GetString(directory.Slice(at, TagLength));
            var record = new TableRecord((int)directory.UInt32(at + 8), (int)directory.UInt32(at + 12));
            if (record.Offset < 0 || record.Length < 0 || (long)record.Offset + record.Length > font.Length)
            {
                throw new PdfFontFormatException($"The font's '{tag}' table lies outside the data.");
            }

            tables.TryAdd(tag, record);
        }

        var missing = requiredTables.FirstOrDefault(tag => !tables.ContainsKey(tag));
        return missing is null ? tables : throw new PdfFontFormatException($"The font has no '{missing}' table.");
    }

    private string ReadPostScriptName()
    {
        var raw = PdfTrueTypeNames.Find(Table(Names), PdfTrueTypeNames.PostScriptId) ?? PdfTrueTypeNames.Find(Table(Names), PdfTrueTypeNames.FamilyId) ?? string.Empty;
        var name = new string(raw.Where(IsNameCharacter).ToArray());
        return name.Length > 0 ? name : throw new PdfFontFormatException("The font has no usable PostScript or family name.");
    }

    // PDF font names allow printable ASCII except the PDF delimiters.
    private static bool IsNameCharacter(char character) => character is > ' ' and <= '~' && !NameDelimiters.Contains(character, StringComparison.Ordinal);

    private readonly record struct TableRecord(int Offset, int Length);
}
