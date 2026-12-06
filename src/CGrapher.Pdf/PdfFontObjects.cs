using System.Text;

namespace CGrapher.Pdf;

/// <summary>Writes the objects of an embedded TrueType font: Type0 font, CIDFontType2, font descriptor, FontFile2 and ToUnicode CMap.</summary>
internal static class PdfFontObjects
{
    /// <summary>PDF font metrics are in thousandths of an em.</summary>
    private const double GlyphSpaceUnits = 1000;

    private const int WidthDecimals = 3;
    private const int AngleDecimals = 2;
    private const int TagLength = 6;
    private const int Letters = 26;
    private const char FirstLetter = 'A';
    private const char TagSeparator = '+';
    private const string AdobeRegistry = "Adobe";
    private const string IdentityOrdering = "Identity";
    private const ulong FnvOffset = 14695981039346656037;
    private const ulong FnvPrime = 1099511628211;

    // Font descriptor flag bits.
    private const int FixedPitch = 1;
    private const int Serif = 2;
    private const int Symbolic = 4;
    private const int Nonsymbolic = 32;
    private const int Italic = 64;

    // Stem width estimate from the weight class; TrueType fonts carry no stem width, and viewers use it only to substitute fonts.
    private const double StemBase = 50;
    private const double StemWeightDivisor = 65;

    public static void Write(
        PdfObjectTable objects,
        PdfReference font,
        PdfTrueTypeFont program,
        byte[] fontFile,
        IReadOnlyDictionary<ushort, string> shown,
        IReadOnlySet<ushort> glyphs)
    {
        var baseFont = program.Embedding == PdfFontEmbedding.FullFontOnly ? program.PostScriptName : SubsetTag(program, glyphs) + TagSeparator + program.PostScriptName;
        var file = objects.Add(PdfStream.Compressed(new PdfDictionary().AddInteger(PdfNames.Length1, fontFile.Length), fontFile));
        var descriptor = objects.Add(Descriptor(program, baseFont, file));
        var descendant = objects.Add(new PdfDictionary()
            .AddName(PdfNames.Type, PdfNames.Font)
            .AddName(PdfNames.Subtype, PdfNames.CidFontType2)
            .AddName(PdfNames.BaseFont, baseFont)
            .Add(PdfNames.CidSystemInfo, SystemInfo())
            .Add(PdfNames.FontDescriptor, descriptor)
            .Add(PdfNames.Widths, Widths(program, shown.Keys))
            .AddName(PdfNames.CidToGidMap, PdfNames.Identity));
        var toUnicode = objects.Add(PdfStream.Compressed(new PdfDictionary(), PdfToUnicodeCMap.Build(shown)));
        objects.Set(font, new PdfDictionary()
            .AddName(PdfNames.Type, PdfNames.Font)
            .AddName(PdfNames.Subtype, PdfNames.Type0)
            .AddName(PdfNames.BaseFont, baseFont)
            .AddName(PdfNames.Encoding, PdfNames.IdentityH)
            .Add(PdfNames.DescendantFonts, new PdfArray().Add(descendant))
            .Add(PdfNames.ToUnicode, toUnicode));
    }

    /// <summary>Six capital letters derived from the font and its glyphs, so equal subsets get equal tags and different ones almost never share one.</summary>
    internal static string SubsetTag(PdfTrueTypeFont program, IReadOnlySet<ushort> glyphs)
    {
        var hash = FnvOffset;
        foreach (var value in Encoding.ASCII.GetBytes(program.PostScriptName))
        {
            hash = (hash ^ value) * FnvPrime;
        }

        foreach (var glyph in glyphs.Order())
        {
            hash = ((hash ^ (byte)(glyph >> 8)) * FnvPrime ^ (byte)glyph) * FnvPrime;
        }

        var tag = new StringBuilder(TagLength);
        for (var i = 0; i < TagLength; i++)
        {
            tag.Append((char)(FirstLetter + (int)(hash % Letters)));
            hash /= Letters;
        }

        return tag.ToString();
    }

    private static PdfDictionary Descriptor(PdfTrueTypeFont program, string baseFont, PdfReference file)
    {
        var metrics = program.Metrics;
        var box = program.BoundingBox;
        var boxArray = new PdfArray()
            .AddInteger(Scale(program, box.XMin))
            .AddInteger(Scale(program, box.YMin))
            .AddInteger(Scale(program, box.XMax))
            .AddInteger(Scale(program, box.YMax));
        var stem = StemBase + Math.Pow(metrics.WeightClass / StemWeightDivisor, 2);
        return new PdfDictionary()
            .AddName(PdfNames.Type, PdfNames.FontDescriptor)
            .AddName(PdfNames.FontName, baseFont)
            .AddInteger(PdfNames.Flags, Flags(program))
            .Add(PdfNames.FontBBox, boxArray)
            .AddReal(PdfNames.ItalicAngle, metrics.ItalicAngle, AngleDecimals)
            .AddInteger(PdfNames.Ascent, Scale(program, metrics.Ascent))
            .AddInteger(PdfNames.Descent, Scale(program, metrics.Descent))
            .AddInteger(PdfNames.CapHeight, Scale(program, metrics.CapHeight))
            .AddInteger(PdfNames.StemV, (long)Math.Round(stem))
            .Add(PdfNames.FontFile2, file);
    }

    private static int Flags(PdfTrueTypeFont program)
    {
        var metrics = program.Metrics;
        var flags = program.IsSymbolic ? Symbolic : Nonsymbolic;
        flags |= metrics.IsFixedPitch ? FixedPitch : 0;
        flags |= metrics.IsSerif ? Serif : 0;
        flags |= metrics.IsItalic ? Italic : 0;
        return flags;
    }

    private static PdfDictionary SystemInfo() => new PdfDictionary()
        .Add(PdfNames.Registry, new PdfString(Encoding.ASCII.GetBytes(AdobeRegistry), false))
        .Add(PdfNames.Ordering, new PdfString(Encoding.ASCII.GetBytes(IdentityOrdering), false))
        .AddInteger(PdfNames.Supplement, 0);

    // Runs of consecutive glyph ids share one entry: "first [w1 w2 ...]".
    private static PdfArray Widths(PdfTrueTypeFont program, IEnumerable<ushort> glyphs)
    {
        var widths = new PdfArray();
        PdfArray? run = null;
        var previous = -1;
        foreach (var glyph in glyphs.Order())
        {
            if (run is null || glyph != previous + 1)
            {
                run = new PdfArray();
                widths.AddInteger(glyph).Add(run);
            }

            run.AddReal(program.AdvanceWidth(glyph) * GlyphSpaceUnits / program.UnitsPerEm, WidthDecimals);
            previous = glyph;
        }

        return widths;
    }

    private static long Scale(PdfTrueTypeFont program, int value) => (long)Math.Round(value * GlyphSpaceUnits / program.UnitsPerEm);
}
