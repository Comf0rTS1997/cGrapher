namespace CGrapher.App.Common;

/// <summary>Pixel sizes for imported images, keeping the aspect ratio.</summary>
internal static class ImageImportSizing
{
    private const int MinPixels = 1;
    private const double NoScale = 1;

    /// <summary>Downscales so the longest side is at most maxPixels; smaller images keep their size.</summary>
    public static (int Width, int Height) Shrink(double width, double height, int maxPixels)
    {
        var scale = Math.Min(NoScale, maxPixels / Math.Max(width, height));
        return Apply(width, height, scale);
    }

    /// <summary>Scales so the longest side is exactly maxPixels, as for vector images that render crisply at any size.</summary>
    public static (int Width, int Height) Scale(double width, double height, int maxPixels)
    {
        var scale = maxPixels / Math.Max(width, height);
        return Apply(width, height, scale);
    }

    private static (int Width, int Height) Apply(double width, double height, double scale)
    {
        // Callers validate sizes read from files first, so an unusable one here is a bug.
        if (!double.IsFinite(width) || !double.IsFinite(height) || width <= 0 || height <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(width), $"The image size {width} x {height} is not usable.");
        }

        return (Math.Max(MinPixels, (int)Math.Round(width * scale)), Math.Max(MinPixels, (int)Math.Round(height * scale)));
    }
}
