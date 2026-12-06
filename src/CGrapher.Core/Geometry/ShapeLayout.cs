using CGrapher.Core.Model;

namespace CGrapher.Core.Geometry;

/// <summary>Label and image boxes in node-local coordinates.</summary>
public static class ShapeLayout
{
    /// <summary>Gap between the node edge and an icon image.</summary>
    public const double ImagePadding = 8;

    /// <summary>Height of the caption under a fill-mode image.</summary>
    public const double CaptionHeight = 40;

    /// <summary>Extra caption width beyond the node, split evenly on both sides.</summary>
    public const double CaptionExtraWidth = 40;

    private const double IconMinSize = 16;
    private const double IconHeightRatio = .55;
    private const double CaptionGap = 4;
    private const double IconLabelGap = 2;
    private const double IconLabelInsetX = 6;
    private const double IconLabelBottomGap = 4;
    private const double DefaultInsetX = 8;
    private const double DefaultInsetY = 4;
    private const double DiamondInsetXRatio = .2;
    private const double DiamondInsetYRatio = .18;
    private const double HexagonLabelInsetRatio = .7;
    private const double ParallelogramLabelInsetRatio = .8;
    private const double EllipseInsetXRatio = .12;
    private const double EllipseInsetYRatio = .1;
    private const double MinBoxSize = 1;

    /// <summary>Square, horizontally centred box for an icon-mode image.</summary>
    public static GeoRect IconBox(double width, double height)
    {
        var size = Math.Max(IconMinSize, Math.Min(width - (2 * ImagePadding), height * IconHeightRatio));
        return new GeoRect((width - size) / 2, ImagePadding, size, size);
    }

    /// <summary>Box the label text wraps inside, accounting for the outline and any image.</summary>
    public static GeoRect LabelBox(DiagramNode node)
    {
        ArgumentNullException.ThrowIfNull(node);
        var (w, h) = (node.Width, node.Height);
        if (node.ImageId is not null)
        {
            return node.ImageMode == DiagramImageMode.Fill ? CaptionBox(w, h) : IconLabelBox(w, h);
        }

        var (insetX, insetY, top) = TextInsets(node.Kind, w, h);
        return new GeoRect(insetX, insetY + top, Math.Max(MinBoxSize, w - (2 * insetX)), Math.Max(MinBoxSize, h - (2 * insetY) - top));
    }

    private static GeoRect CaptionBox(double w, double h) =>
        new(-CaptionExtraWidth / 2, h + CaptionGap, w + CaptionExtraWidth, CaptionHeight);

    private static GeoRect IconLabelBox(double w, double h)
    {
        var icon = IconBox(w, h);
        var top = icon.Bottom + IconLabelGap;
        return new GeoRect(IconLabelInsetX, top, Math.Max(MinBoxSize, w - (2 * IconLabelInsetX)), Math.Max(MinBoxSize, h - top - IconLabelBottomGap));
    }

    private static (double InsetX, double InsetY, double Top) TextInsets(DiagramNodeKind kind, double w, double h) => kind switch
    {
        DiagramNodeKind.Diamond => (w * DiamondInsetXRatio, h * DiamondInsetYRatio, 0),
        DiagramNodeKind.Hexagon => (ShapeMetrics.HexagonInset(w, h) * HexagonLabelInsetRatio, DefaultInsetY, 0),
        DiagramNodeKind.Parallelogram => (ShapeMetrics.ParallelogramSkew(w) * ParallelogramLabelInsetRatio, DefaultInsetY, 0),
        DiagramNodeKind.Ellipse => (w * EllipseInsetXRatio, h * EllipseInsetYRatio, 0),
        DiagramNodeKind.Cylinder => (DefaultInsetX, DefaultInsetY, ShapeMetrics.CylinderCap(h)),
        _ => (DefaultInsetX, DefaultInsetY, 0),
    };
}
