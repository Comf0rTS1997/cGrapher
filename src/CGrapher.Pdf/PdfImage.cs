namespace CGrapher.Pdf;

/// <summary>An image XObject of one document; draw it as often as needed, its data is stored once.</summary>
public sealed class PdfImage
{
    private readonly PdfDocument owner;

    internal PdfImage(PdfDocument owner, PdfReference reference, int pixelWidth, int pixelHeight)
    {
        this.owner = owner;
        Reference = reference;
        PixelWidth = pixelWidth;
        PixelHeight = pixelHeight;
    }

    public int PixelWidth { get; }

    public int PixelHeight { get; }

    internal PdfReference Reference { get; }

    internal void EnsureOwner(PdfDocument document)
    {
        if (!ReferenceEquals(owner, document))
        {
            throw new ArgumentException("The image belongs to another document.");
        }
    }
}
