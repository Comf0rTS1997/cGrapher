using CGrapher.Pdf;

namespace CGrapher.App.Export;

/// <summary>A prepared image: JPEG bytes to pass through, or decoded pixels.</summary>
public sealed record ExportPdfImageData(ReadOnlyMemory<byte> Jpeg, PdfPixelImage? Pixels)
{
    /// <summary>Adds the image to the document, smoothed when scaled as the canvas draws it.</summary>
    public PdfImage AddTo(PdfDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        return Pixels is null ? document.AddJpeg(Jpeg, true) : document.AddImage(Pixels, true);
    }
}

/// <summary>The prepared images of one export, added to its document on first use so each is stored once however often it is drawn.</summary>
public sealed class ExportPdfImageSet
{
    private readonly IReadOnlyDictionary<string, ExportPdfImageData?> prepared;
    private readonly Dictionary<string, PdfImage> added = new(StringComparer.Ordinal);

    public ExportPdfImageSet(IReadOnlyDictionary<string, ExportPdfImageData?> prepared)
    {
        this.prepared = prepared;
    }

    /// <summary>The document's image, or null when the image could not be read; the image must have been loaded.</summary>
    public PdfImage? Get(PdfDocument document, string imageId)
    {
        if (added.TryGetValue(imageId, out var image))
        {
            return image;
        }

        if (!prepared.TryGetValue(imageId, out var data))
        {
            throw new InvalidOperationException($"Image '{imageId}' was drawn before it was loaded.");
        }

        if (data is null)
        {
            return null;
        }

        image = data.AddTo(document);
        added.Add(imageId, image);
        return image;
    }
}
