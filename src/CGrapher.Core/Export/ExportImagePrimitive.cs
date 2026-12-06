using CGrapher.Core.Geometry;
using CGrapher.Core.Model;

namespace CGrapher.Core.Export;

/// <summary>Document image fitted into a box; draw the Source pixels into Destination, clipped to Clip when set.</summary>
public sealed class ExportImagePrimitive : ExportPrimitive
{
    private const double Half = .5;

    public ExportImagePrimitive(
        ExportPrimitiveRole role,
        string? sourceId,
        DiagramImage image,
        int pixelWidth,
        int pixelHeight,
        GeoRect box,
        ExportImageFit fit,
        GeoPath? clip)
        : this(role, sourceId, image, pixelWidth, pixelHeight, box, fit, clip, Layout(pixelWidth, pixelHeight, box, fit))
    {
    }

    private ExportImagePrimitive(
        ExportPrimitiveRole role,
        string? sourceId,
        DiagramImage image,
        int pixelWidth,
        int pixelHeight,
        GeoRect box,
        ExportImageFit fit,
        GeoPath? clip,
        (GeoRect Destination, GeoRect Source) layout)
        : base(role, sourceId, clip is null ? layout.Destination : ExportGeometry.Intersect(layout.Destination, ExportGeometry.PaintBounds(clip, null)))
    {
        ArgumentNullException.ThrowIfNull(image);
        Image = image;
        PixelWidth = pixelWidth;
        PixelHeight = pixelHeight;
        Box = box;
        Fit = fit;
        Clip = clip;
        Destination = layout.Destination;
        Source = layout.Source;
    }

    public DiagramImage Image { get; }

    public string ImageId => Image.Id;

    public string MimeType => Image.MimeType;

    /// <summary>Encoded PNG or JPEG bytes, ready for a data URI or a decoder.</summary>
    public ReadOnlyMemory<byte> Data => Image.Data;

    public int PixelWidth { get; }

    public int PixelHeight { get; }

    /// <summary>Box the image is fitted into, for writers with a native fit such as SVG preserveAspectRatio.</summary>
    public GeoRect Box { get; }

    public ExportImageFit Fit { get; }

    /// <summary>Where the drawn pixels land: the centred fitted rectangle for Meet, the whole box for Slice.</summary>
    public GeoRect Destination { get; }

    /// <summary>Pixels that are drawn: the whole image for Meet, a centred crop with the box's aspect for Slice.</summary>
    public GeoRect Source { get; }

    /// <summary>Outline the image is clipped to (fill-mode shapes), or null.</summary>
    public GeoPath? Clip { get; }

    internal override ExportPrimitive Offset(double dx, double dy) => new ExportImagePrimitive(
        Role,
        SourceId,
        Image,
        PixelWidth,
        PixelHeight,
        Box.Offset(dx, dy),
        Fit,
        Clip is null ? null : ExportGeometry.Translate(Clip, dx, dy));

    // Mirrors the canvas's CanvasImageFit, which follows SVG's xMidYMid meet and slice.
    private static (GeoRect Destination, GeoRect Source) Layout(int pixelWidth, int pixelHeight, GeoRect box, ExportImageFit fit)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(pixelWidth);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(pixelHeight);
        var whole = new GeoRect(0, 0, pixelWidth, pixelHeight);
        if (fit == ExportImageFit.Meet)
        {
            var scale = Math.Min(box.Width / pixelWidth, box.Height / pixelHeight);
            var (width, height) = (pixelWidth * scale, pixelHeight * scale);
            return (new GeoRect(box.X + ((box.Width - width) * Half), box.Y + ((box.Height - height) * Half), width, height), whole);
        }

        var cover = Math.Max(box.Width / pixelWidth, box.Height / pixelHeight);
        var (cropWidth, cropHeight) = (box.Width / cover, box.Height / cover);
        return (box, new GeoRect((pixelWidth - cropWidth) * Half, (pixelHeight - cropHeight) * Half, cropWidth, cropHeight));
    }
}
