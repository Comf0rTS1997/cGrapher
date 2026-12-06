using CGrapher.Core.Model;

namespace CGrapher.Core.Geometry;

/// <summary>Node outlines in node-local coordinates (origin at the node's top-left corner).</summary>
public static class ShapeOutline
{
    public static GeoPath Build(DiagramNode node)
    {
        ArgumentNullException.ThrowIfNull(node);
        return Build(node.Kind, node.Width, node.Height);
    }

    /// <summary>Outline for a kind and size; text and sections use a plain rectangle.</summary>
    public static GeoPath Build(DiagramNodeKind kind, double width, double height) => kind switch
    {
        DiagramNodeKind.RoundedRectangle => RoundedRectangle(width, height),
        DiagramNodeKind.Ellipse => Ellipse(width, height),
        DiagramNodeKind.Diamond => Diamond(width, height),
        DiagramNodeKind.Hexagon => Hexagon(width, height),
        DiagramNodeKind.Parallelogram => Parallelogram(width, height),
        DiagramNodeKind.Cylinder => Cylinder(width, height),
        _ => Rectangle(width, height),
    };

    /// <summary>Front rim of a cylinder's top cap, stroked over the body.</summary>
    public static GeoPath CylinderRim(double width, double height)
    {
        var cap = ShapeMetrics.CylinderCap(height);
        return new GeoPathBuilder()
            .MoveTo(0, cap)
            .ArcTo(width, cap, width / 2, cap, false, false)
            .Build();
    }

    private static GeoPath Rectangle(double w, double h) =>
        new GeoPathBuilder().MoveTo(0, 0).LineTo(w, 0).LineTo(w, h).LineTo(0, h).Close().Build();

    private static GeoPath RoundedRectangle(double w, double h)
    {
        var r = Math.Min(ShapeMetrics.RoundedCornerRadius, Math.Min(w / 2, h / 2));
        return new GeoPathBuilder()
            .MoveTo(r, 0)
            .LineTo(w - r, 0)
            .ArcTo(w, r, r, r, false, true)
            .LineTo(w, h - r)
            .ArcTo(w - r, h, r, r, false, true)
            .LineTo(r, h)
            .ArcTo(0, h - r, r, r, false, true)
            .LineTo(0, r)
            .ArcTo(r, 0, r, r, false, true)
            .Close()
            .Build();
    }

    private static GeoPath Ellipse(double w, double h) => new GeoPathBuilder()
        .MoveTo(0, h / 2)
        .ArcTo(w, h / 2, w / 2, h / 2, true, true)
        .ArcTo(0, h / 2, w / 2, h / 2, true, true)
        .Close()
        .Build();

    private static GeoPath Diamond(double w, double h) =>
        new GeoPathBuilder().MoveTo(w / 2, 0).LineTo(w, h / 2).LineTo(w / 2, h).LineTo(0, h / 2).Close().Build();

    private static GeoPath Hexagon(double w, double h)
    {
        var inset = ShapeMetrics.HexagonInset(w, h);
        return new GeoPathBuilder()
            .MoveTo(inset, 0)
            .LineTo(w - inset, 0)
            .LineTo(w, h / 2)
            .LineTo(w - inset, h)
            .LineTo(inset, h)
            .LineTo(0, h / 2)
            .Close()
            .Build();
    }

    private static GeoPath Parallelogram(double w, double h)
    {
        var skew = ShapeMetrics.ParallelogramSkew(w);
        return new GeoPathBuilder().MoveTo(skew, 0).LineTo(w, 0).LineTo(w - skew, h).LineTo(0, h).Close().Build();
    }

    private static GeoPath Cylinder(double w, double h)
    {
        var cap = ShapeMetrics.CylinderCap(h);
        return new GeoPathBuilder()
            .MoveTo(0, cap)
            .ArcTo(w, cap, w / 2, cap, false, true)
            .LineTo(w, h - cap)
            .ArcTo(0, h - cap, w / 2, cap, false, true)
            .Close()
            .Build();
    }
}
