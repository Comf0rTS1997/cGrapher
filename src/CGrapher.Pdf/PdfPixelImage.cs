namespace CGrapher.Pdf;

/// <summary>Decoded 8-bit pixels: RGB samples row by row from the top, and optionally one straight (not premultiplied) alpha sample per pixel.</summary>
public sealed class PdfPixelImage
{
    private const int RgbBytes = 3;

    /// <summary>An opaque image.</summary>
    public PdfPixelImage(int width, int height, ReadOnlyMemory<byte> rgb)
        : this(width, height, rgb, ReadOnlyMemory<byte>.Empty)
    {
    }

    /// <summary>An image with transparency; empty alpha means opaque.</summary>
    public PdfPixelImage(int width, int height, ReadOnlyMemory<byte> rgb, ReadOnlyMemory<byte> alpha)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        var pixels = (long)width * height;
        if (rgb.Length != pixels * RgbBytes)
        {
            throw new ArgumentException($"A {width}×{height} image needs {pixels * RgbBytes} RGB bytes, not {rgb.Length}.", nameof(rgb));
        }

        if (!alpha.IsEmpty && alpha.Length != pixels)
        {
            throw new ArgumentException($"A {width}×{height} image needs {pixels} alpha bytes, not {alpha.Length}.", nameof(alpha));
        }

        Width = width;
        Height = height;
        Rgb = rgb;
        Alpha = alpha;
    }

    public int Width { get; }

    public int Height { get; }

    public ReadOnlyMemory<byte> Rgb { get; }

    /// <summary>Gets one alpha byte per pixel, or nothing when the image is opaque.</summary>
    public ReadOnlyMemory<byte> Alpha { get; }

    public bool HasAlpha => !Alpha.IsEmpty;
}
