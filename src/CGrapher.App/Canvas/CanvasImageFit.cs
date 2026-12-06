using CGrapher.Core.Geometry;
using Windows.Foundation;

namespace CGrapher.App.Canvas;

/// <summary>SVG preserveAspectRatio "xMidYMid meet" and "xMidYMid slice" for drawing images.</summary>
internal static class CanvasImageFit
{
    /// <summary>Destination rectangle that fits the whole image inside the box, centred.</summary>
    public static Rect Meet(Size image, GeoRect box)
    {
        var scale = Math.Min(box.Width / image.Width, box.Height / image.Height);
        var width = image.Width * scale;
        var height = image.Height * scale;
        return new Rect(box.X + ((box.Width - width) * CanvasRatios.Half), box.Y + ((box.Height - height) * CanvasRatios.Half), width, height);
    }

    /// <summary>Centred source rectangle with the destination's aspect, so the image covers it and the rest is cropped.</summary>
    public static Rect Slice(Size image, Rect destination)
    {
        var scale = Math.Max(destination.Width / image.Width, destination.Height / image.Height);
        var width = destination.Width / scale;
        var height = destination.Height / scale;
        return new Rect((image.Width - width) * CanvasRatios.Half, (image.Height - height) * CanvasRatios.Half, width, height);
    }
}
