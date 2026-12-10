using System.Buffers.Binary;
using System.Runtime.InteropServices;
using System.Text;
using CGrapher.Pdf;

namespace CGrapher.App.Export;

/// <summary>Finds installed faces in DirectWrite's system font collection, which the canvas draws from, and reads their tables for embedding.</summary>
public sealed unsafe partial class ExportPdfFontLocator : IDisposable
{
    private const string DirectWriteLibrary = "dwrite.dll";
    private const int SharedFactoryType = 0;
    private const int NormalStretch = 5;
    private const int NormalStyle = 0;
    private const int ItalicStyle = 2;
    private const int BoldSimulation = 1;
    private const int ObliqueSimulation = 2;
    private const int MinWeight = 1;
    private const int MaxWeight = 999;
    private const int False = 0;

    // COM vtable slots of the methods called; every interface starts with IUnknown's three.
    private const int ReleaseSlot = 2;
    private const int FactoryGetSystemFontCollectionSlot = 3;
    private const int CollectionGetFontFamilySlot = 4;
    private const int CollectionFindFamilyNameSlot = 5;
    private const int FamilyGetFirstMatchingFontSlot = 7;
    private const int FontGetSimulationsSlot = 10;
    private const int FontCreateFontFaceSlot = 13;
    private const int FaceTryGetFontTableSlot = 12;
    private const int FaceReleaseFontTableSlot = 13;

    private static readonly Guid factoryInterface = new("b859ee5a-d838-4b5b-a2e8-1adc7d93db48");

    private readonly Lock gate = new();
    private nint factory;
    private nint collection;
    private bool disposed;

    /// <summary>The face DirectWrite draws the family in at this weight and slant, with the styles it simulates; null when the family is not installed; throws PdfFontFormatException for a face without TrueType outlines.</summary>
    public ExportPdfFace? Find(string family, int weight, bool italic)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(family);
        lock (gate)
        {
            ObjectDisposedException.ThrowIf(disposed, this);
            var fonts = SystemFonts();
            if (!TryFindFamily(fonts, family, out var index))
            {
                return null;
            }

            var fontFamily = FontFamily(fonts, index);
            try
            {
                return MatchingFace(fontFamily, weight, italic);
            }
            finally
            {
                Release(fontFamily);
            }
        }
    }

    public void Dispose()
    {
        lock (gate)
        {
            if (disposed)
            {
                return;
            }

            disposed = true;
            ReleaseIfSet(ref collection);
            ReleaseIfSet(ref factory);
        }
    }

    [LibraryImport(DirectWriteLibrary)]
    private static partial int DWriteCreateFactory(int factoryType, in Guid iid, out nint created);

    private static nint Method(nint instance, int slot) => (*(nint**)instance)[slot];

    private static void Check(int result) => Marshal.ThrowExceptionForHR(result);

    private static void Release(nint instance) => ((delegate* unmanaged[Stdcall]<nint, uint>)Method(instance, ReleaseSlot))(instance);

    private static void ReleaseIfSet(ref nint instance)
    {
        if (instance != 0)
        {
            Release(instance);
            instance = 0;
        }
    }

    private static bool TryFindFamily(nint fonts, string family, out uint index)
    {
        uint found;
        int exists;
        fixed (char* name = family)
        {
            Check(((delegate* unmanaged[Stdcall]<nint, char*, uint*, int*, int>)Method(fonts, CollectionFindFamilyNameSlot))(fonts, name, &found, &exists));
        }

        index = found;
        return exists != False;
    }

    private static nint FontFamily(nint fonts, uint index)
    {
        nint fontFamily;
        Check(((delegate* unmanaged[Stdcall]<nint, uint, nint*, int>)Method(fonts, CollectionGetFontFamilySlot))(fonts, index, &fontFamily));
        return fontFamily;
    }

    // The same match the canvas text layout makes, so the PDF embeds the face the canvas draws, simulated styles included.
    private static ExportPdfFace MatchingFace(nint fontFamily, int weight, bool italic)
    {
        nint font;
        var style = italic ? ItalicStyle : NormalStyle;
        var getFirstMatchingFont = (delegate* unmanaged[Stdcall]<nint, int, int, int, nint*, int>)Method(fontFamily, FamilyGetFirstMatchingFontSlot);
        Check(getFirstMatchingFont(fontFamily, Math.Clamp(weight, MinWeight, MaxWeight), NormalStretch, style, &font));
        try
        {
            var simulations = ((delegate* unmanaged[Stdcall]<nint, int>)Method(font, FontGetSimulationsSlot))(font);
            var face = FontFace(font);
            try
            {
                return new ExportPdfFace(PdfTrueTypeFont.FromTables(tag => Table(face, tag)), Simulation(simulations));
            }
            finally
            {
                Release(face);
            }
        }
        finally
        {
            Release(font);
        }
    }

    private static nint FontFace(nint font)
    {
        nint face;
        Check(((delegate* unmanaged[Stdcall]<nint, nint*, int>)Method(font, FontCreateFontFaceSlot))(font, &face));
        return face;
    }

    // DirectWrite lends the table's memory until it is released, so the bytes are copied first; a missing table has nothing to release.
    private static byte[]? Table(nint face, string tag)
    {
        void* data;
        uint size;
        void* context;
        int exists;
        var tryGetFontTable = (delegate* unmanaged[Stdcall]<nint, uint, void**, uint*, void**, int*, int>)Method(face, FaceTryGetFontTableSlot);
        Check(tryGetFontTable(face, TableTag(tag), &data, &size, &context, &exists));
        if (exists == False)
        {
            return null;
        }

        try
        {
            return new ReadOnlySpan<byte>(data, checked((int)size)).ToArray();
        }
        finally
        {
            ((delegate* unmanaged[Stdcall]<nint, void*, void>)Method(face, FaceReleaseFontTableSlot))(face, context);
        }
    }

    // DWRITE_MAKE_OPENTYPE_TAG packs the four tag characters little-endian.
    private static uint TableTag(string tag) => BinaryPrimitives.ReadUInt32LittleEndian(Encoding.ASCII.GetBytes(tag));

    private static PdfFontSimulation Simulation(int simulations) =>
        ((simulations & BoldSimulation) != 0 ? PdfFontSimulation.Bold : PdfFontSimulation.None)
        | ((simulations & ObliqueSimulation) != 0 ? PdfFontSimulation.Italic : PdfFontSimulation.None);

    // Only fonts installed on this machine: the collection is never asked to check for updates, and downloadable fonts are not part of it.
    private nint SystemFonts()
    {
        if (collection != 0)
        {
            return collection;
        }

        if (factory == 0)
        {
            Check(DWriteCreateFactory(SharedFactoryType, in factoryInterface, out factory));
        }

        nint created;
        Check(((delegate* unmanaged[Stdcall]<nint, nint*, int, int>)Method(factory, FactoryGetSystemFontCollectionSlot))(factory, &created, False));
        collection = created;
        return collection;
    }
}
