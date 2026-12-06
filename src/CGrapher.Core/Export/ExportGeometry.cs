using CGrapher.Core.Geometry;

namespace CGrapher.Core.Export;

/// <summary>Path translation and paint bounds for building export scenes.</summary>
internal static class ExportGeometry
{
    // Enough segments that flattened curves stay within a tenth of a unit of the true outline.
    private const int BoundsCurveSegments = 32;
    private const double SnapTolerance = 1e-6;
    private const double ClosedTolerance = 1e-9;
    private const double Half = .5;

    public static GeoPath Translate(GeoPath path, double dx, double dy)
    {
        ArgumentNullException.ThrowIfNull(path);
        var offset = new GeoPoint(dx, dy);
        var builder = new GeoPathBuilder();
        foreach (var command in path.Commands)
        {
            AppendTranslated(builder, command, offset);
        }

        return builder.Build();
    }

    /// <summary>Area the path paints when filled and stroked, miter tips included.</summary>
    public static GeoRect PaintBounds(GeoPath path, ExportStroke? stroke)
    {
        ArgumentNullException.ThrowIfNull(path);
        var subpaths = path.Flatten(BoundsCurveSegments);
        var bounds = GeoRect.Union(subpaths.SelectMany(points => points).Select(point => new GeoRect(point.X, point.Y, 0, 0)))
            ?? throw new ArgumentException("The path has no points.", nameof(path));
        if (stroke is null)
        {
            return bounds;
        }

        var halfWidth = stroke.Width * Half;
        bounds = bounds.Inflate(halfWidth);
        if (stroke.Join != ExportLineJoin.Miter)
        {
            return bounds;
        }

        foreach (var subpath in subpaths)
        {
            bounds = IncludeMiterTips(bounds, subpath, halfWidth);
        }

        return bounds;
    }

    public static GeoRect Union(GeoRect a, GeoRect b)
    {
        var left = Math.Min(a.X, b.X);
        var top = Math.Min(a.Y, b.Y);
        return new GeoRect(left, top, Math.Max(a.Right, b.Right) - left, Math.Max(a.Bottom, b.Bottom) - top);
    }

    /// <summary>Overlap of two rectangles, zero-sized when they do not overlap.</summary>
    public static GeoRect Intersect(GeoRect a, GeoRect b)
    {
        var left = Math.Max(a.X, b.X);
        var top = Math.Max(a.Y, b.Y);
        return new GeoRect(left, top, Math.Max(0, Math.Min(a.Right, b.Right) - left), Math.Max(0, Math.Min(a.Bottom, b.Bottom) - top));
    }

    /// <summary>Grows the rectangle to whole world units, so 1× exports put world pixels on output pixels like the canvas at 100 %.</summary>
    public static GeoRect SnapOut(GeoRect rect)
    {
        var left = Math.Floor(rect.X + SnapTolerance);
        var top = Math.Floor(rect.Y + SnapTolerance);
        return new GeoRect(left, top, Math.Ceiling(rect.Right - SnapTolerance) - left, Math.Ceiling(rect.Bottom - SnapTolerance) - top);
    }

    /// <summary>Closed polygon through the points.</summary>
    public static GeoPath Polygon(IReadOnlyList<GeoPoint> points)
    {
        var builder = new GeoPathBuilder().MoveTo(points[0]);
        for (var i = 1; i < points.Count; i++)
        {
            builder.LineTo(points[i]);
        }

        return builder.Close().Build();
    }

    private static void AppendTranslated(GeoPathBuilder builder, GeoPathCommand command, GeoPoint offset)
    {
        switch (command)
        {
            case GeoMoveTo move:
                builder.MoveTo(move.To + offset);
                break;
            case GeoLineTo line:
                builder.LineTo(line.To + offset);
                break;
            case GeoArcTo arc:
                var to = arc.To + offset;
                builder.ArcTo(to.X, to.Y, arc.RadiusX, arc.RadiusY, arc.IsLargeArc, arc.IsClockwise);
                break;
            case GeoQuadTo quad:
                builder.QuadTo(quad.Control + offset, quad.To + offset);
                break;
            case GeoCubicTo cubic:
                builder.CubicTo(cubic.Control1 + offset, cubic.Control2 + offset, cubic.To + offset);
                break;
            case GeoClose:
                builder.Close();
                break;
            default:
                throw new InvalidOperationException($"Unsupported path command {command.GetType().Name}.");
        }
    }

    private static GeoRect IncludeMiterTips(GeoRect bounds, IReadOnlyList<GeoPoint> path, double halfWidth)
    {
        // Repeated points (an arc ending where Close returns) have no direction and would fake a corner.
        var points = path.Where((point, i) => i == 0 || point.DistanceTo(path[i - 1]) >= ClosedTolerance).ToArray();
        var closed = points.Length > 2 && points[0].DistanceTo(points[^1]) < ClosedTolerance;
        var count = closed ? points.Length - 1 : points.Length;
        var first = closed ? 0 : 1;
        var last = closed ? count : count - 1;
        for (var i = first; i < last; i++)
        {
            var tip = MiterTip(points[(i - 1 + count) % count], points[i], points[(i + 1) % count], halfWidth);
            bounds = Union(bounds, new GeoRect(tip.X, tip.Y, 0, 0));
        }

        return bounds;
    }

    // The miter reaches halfWidth / sin(angle / 2) out along the corner's outer bisector, capped at the miter limit.
    private static GeoPoint MiterTip(GeoPoint previous, GeoPoint vertex, GeoPoint next, double halfWidth)
    {
        var incoming = (vertex - previous).Normalized();
        var outgoing = (next - vertex).Normalized();
        var outward = (incoming - outgoing).Normalized();
        var cosAngle = -((incoming.X * outgoing.X) + (incoming.Y * outgoing.Y));
        var sinHalfAngle = Math.Sqrt(Math.Max(0, (1 - cosAngle) * Half));
        var length = sinHalfAngle == 0 ? 0 : Math.Min(ExportStroke.MiterLimit * halfWidth, halfWidth / sinHalfAngle);
        return vertex + (outward * length);
    }
}
