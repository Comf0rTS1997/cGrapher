namespace CGrapher.Core.Export;

/// <summary>Pixel size of a raster export and the resolution to write into the file.</summary>
public readonly record struct ExportRasterSize(int PixelWidth, int PixelHeight, double Scale, double Dpi)
{
    /// <summary>Longest side Direct2D bitmaps reliably support.</summary>
    public const int MaxPixelSide = 16384;

    /// <summary>Most pixels rendered at once (512 MB of BGRA), so a huge export fails up front instead of exhausting memory.</summary>
    public const long MaxPixelCount = 128L * 1024 * 1024;

    public bool IsTooLarge => PixelWidth > MaxPixelSide || PixelHeight > MaxPixelSide || ((long)PixelWidth * PixelHeight) > MaxPixelCount;
}
