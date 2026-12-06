namespace CGrapher.Pdf;

/// <summary>What a font's licence allows a document to embed, from its OpenType OS/2 fsType flags.</summary>
public enum PdfFontEmbedding
{
    /// <summary>Embedding is allowed and a subset of the used glyphs is enough.</summary>
    Subset,

    /// <summary>Embedding is allowed, but only of the whole font (the no-subsetting flag 0x0100).</summary>
    FullFontOnly,

    /// <summary>Restricted-licence embedding (0x0002 without a less restrictive flag): the font must not be embedded.</summary>
    Restricted,

    /// <summary>Only bitmaps may be embedded (0x0200); this writer embeds outlines, so it does not embed the font.</summary>
    BitmapOnly,
}

/// <summary>Helpers for <see cref="PdfFontEmbedding"/>.</summary>
public static class PdfFontEmbeddings
{
    public static bool AllowsEmbedding(this PdfFontEmbedding embedding) => embedding is PdfFontEmbedding.Subset or PdfFontEmbedding.FullFontOnly;

    /// <summary>Permission of an OS/2 fsType value; when several usage bits are set, the least restrictive wins, as OpenType asks.</summary>
    public static PdfFontEmbedding FromFsType(ushort fsType)
    {
        const ushort RestrictedLicense = 0x0002;
        const ushort PreviewAndPrint = 0x0004;
        const ushort Editable = 0x0008;
        const ushort NoSubsetting = 0x0100;
        const ushort BitmapOnly = 0x0200;
        if ((fsType & RestrictedLicense) != 0 && (fsType & (PreviewAndPrint | Editable)) == 0)
        {
            return PdfFontEmbedding.Restricted;
        }

        if ((fsType & BitmapOnly) != 0)
        {
            return PdfFontEmbedding.BitmapOnly;
        }

        return (fsType & NoSubsetting) != 0 ? PdfFontEmbedding.FullFontOnly : PdfFontEmbedding.Subset;
    }
}
