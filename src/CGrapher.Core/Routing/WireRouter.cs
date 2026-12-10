using CGrapher.Core.Geometry;
using CGrapher.Core.Model;

namespace CGrapher.Core.Routing;

/// <summary>Resolves wire ends and routes elbow, curved and straight wires.</summary>
public static class WireRouter
{
    /// <summary>Distance an elbow wire travels straight out of a port before turning.</summary>
    public const double ElbowGap = 22;

    public const double ElbowCornerRadius = 10;

    /// <summary>Fraction of the arrowhead length the line is pulled back so the stroke never pokes past the tip.</summary>
    public const double ArrowInset = .7;

    private const double CurveHandleRatio = .45;
    private const double CurveMinHandle = 24;
    private const double CurveMaxHandle = 180;
    private const double BezierEndWeight = .125;
    private const double BezierControlWeight = .375;
    private const double DuplicatePointTolerance = .5;
    private const int HitTestCurveSegments = 8;

    public static WireTerminals ResolveTerminals(DiagramDocument document, DiagramWire wire)
    {
        ArgumentNullException.ThrowIfNull(wire);
        return ResolveTerminals(document, wire.From, wire.To);
    }

    /// <summary>End points and sides; auto sides face the other end, loose ends point back toward it.</summary>
    public static WireTerminals ResolveTerminals(DiagramDocument document, DiagramWireEnd from, DiagramWireEnd to)
    {
        ArgumentNullException.ThrowIfNull(document);
        var a = from as DiagramWireEnd.Attached;
        var b = to as DiagramWireEnd.Attached;
        var nodeA = a is null ? null : document.GetNode(a.NodeId);
        var nodeB = b is null ? null : document.GetNode(b.NodeId);
        if (nodeA is not null && nodeB is not null)
        {
            var (startSide, endSide) = ResolveSides(nodeA, a!.Side, nodeB, b!.Side);
            return new WireTerminals(ShapePorts.Position(nodeA, startSide), startSide, ShapePorts.Position(nodeB, endSide), endSide);
        }

        if (nodeA is not null)
        {
            var loose = ((DiagramWireEnd.Loose)to).Point;
            var side = a!.Side ?? ShapePorts.FacingSide(nodeA.Bounds, loose);
            var port = ShapePorts.Position(nodeA, side);
            return new WireTerminals(port, side, loose, ShapePorts.FreeSide(port, loose));
        }

        if (nodeB is not null)
        {
            var loose = ((DiagramWireEnd.Loose)from).Point;
            var side = b!.Side ?? ShapePorts.FacingSide(nodeB.Bounds, loose);
            var port = ShapePorts.Position(nodeB, side);
            return new WireTerminals(loose, ShapePorts.FreeSide(port, loose), port, side);
        }

        var start = ((DiagramWireEnd.Loose)from).Point;
        var end = ((DiagramWireEnd.Loose)to).Point;
        return new WireTerminals(start, ShapePorts.FreeSide(end, start), end, ShapePorts.FreeSide(start, end));
    }

    /// <summary>Fills in automatic sides between two attached nodes.</summary>
    public static (DiagramPortSide Start, DiagramPortSide End) ResolveSides(DiagramNode a, DiagramPortSide? sideA, DiagramNode b, DiagramPortSide? sideB)
    {
        ArgumentNullException.ThrowIfNull(a);
        ArgumentNullException.ThrowIfNull(b);
        var target = sideB is { } fixedB ? ShapePorts.Position(b, fixedB) : b.Center;
        var start = sideA ?? ShapePorts.FacingSide(a.Bounds, target);
        var end = sideB ?? ShapePorts.FacingSide(b.Bounds, ShapePorts.Position(a, start));
        return (start, end);
    }

    /// <summary>Orthogonal route points: start, gap point, turns, gap point, end.</summary>
    public static IReadOnlyList<GeoPoint> ElbowPoints(WireTerminals terminals)
    {
        var gap = ElbowGapFor(terminals);
        var a = terminals.Start + (ShapePorts.Direction(terminals.StartSide) * gap);
        var b = terminals.End + (ShapePorts.Direction(terminals.EndSide) * gap);
        List<GeoPoint> points = [terminals.Start, a];
        points.AddRange(ElbowTurns(a, terminals.StartSide, b, terminals.EndSide));
        points.Add(b);
        points.Add(terminals.End);
        return points;
    }

    /// <summary>Polyline with corners rounded by quadratic curves, skipping near-duplicate points.</summary>
    public static GeoPath RoundedPolyline(IReadOnlyList<GeoPoint> points, double radius)
    {
        ArgumentNullException.ThrowIfNull(points);
        if (points.Count == 0)
        {
            throw new ArgumentException("At least one point is required.", nameof(points));
        }

        var kept = new List<GeoPoint>(points.Count);
        for (var i = 0; i < points.Count; i++)
        {
            if (i == 0 || points[i].DistanceTo(points[i - 1]) > DuplicatePointTolerance)
            {
                kept.Add(points[i]);
            }
        }

        var builder = new GeoPathBuilder().MoveTo(kept[0]);
        for (var i = 1; i < kept.Count - 1; i++)
        {
            var (a, b, c) = (kept[i - 1], kept[i], kept[i + 1]);
            var incoming = a.DistanceTo(b);
            var outgoing = b.DistanceTo(c);
            var r = Math.Min(radius, Math.Min(incoming / 2, outgoing / 2));
            builder.LineTo(b + ((a - b) / incoming * r)).QuadTo(b, b + ((c - b) / outgoing * r));
        }

        return builder.LineTo(kept[^1]).Build();
    }

    /// <summary>Point halfway along the polyline's length.</summary>
    public static GeoPoint PolylineMidpoint(IReadOnlyList<GeoPoint> points)
    {
        ArgumentNullException.ThrowIfNull(points);
        if (points.Count == 0)
        {
            throw new ArgumentException("At least one point is required.", nameof(points));
        }

        var lengths = new double[points.Count - 1];
        for (var i = 0; i < lengths.Length; i++)
        {
            lengths[i] = points[i].DistanceTo(points[i + 1]);
        }

        var remaining = lengths.Sum() / 2;
        for (var i = 0; i < lengths.Length; i++)
        {
            if (remaining <= lengths[i])
            {
                var t = lengths[i] != 0 ? remaining / lengths[i] : 0;
                return points[i].Lerp(points[i + 1], t);
            }

            remaining -= lengths[i];
        }

        return points[^1];
    }

    public static WireRoute Route(DiagramRouting routing, WireTerminals terminals) => routing switch
    {
        DiagramRouting.Straight => StraightRoute(terminals),
        DiagramRouting.Elbow => ElbowRoute(terminals),
        DiagramRouting.Curved => CurvedRoute(terminals),
        _ => throw new ArgumentOutOfRangeException(nameof(routing), routing, "Unknown wire routing."),
    };

    public static WireGeometry Build(DiagramDocument document, DiagramWire wire) => Build(wire, ResolveTerminals(document, wire));

    public static WireGeometry Build(DiagramWire wire, WireTerminals terminals)
    {
        ArgumentNullException.ThrowIfNull(wire);
        return Build(wire.Routing, wire.Width, wire.ArrowStart, wire.ArrowEnd, terminals);
    }

    /// <summary>Route shortened under arrowheads, plus arrow polygons, label anchor and hit-test polyline.</summary>
    public static WireGeometry Build(DiagramRouting routing, double strokeWidth, bool arrowStart, bool arrowEnd, WireTerminals terminals)
    {
        var straight = routing == DiagramRouting.Straight;
        var along = (terminals.End - terminals.Start).Normalized();
        var pullBack = ArrowInset * WireArrowHead.Length(strokeWidth);
        var endDirection = straight ? along : -ShapePorts.Direction(terminals.EndSide);
        var startDirection = straight ? -along : -ShapePorts.Direction(terminals.StartSide);
        var start = arrowStart ? terminals.Start - (startDirection * pullBack) : terminals.Start;
        var end = arrowEnd ? terminals.End - (endDirection * pullBack) : terminals.End;
        var route = Route(routing, new WireTerminals(start, terminals.StartSide, end, terminals.EndSide));
        var arrows = new List<WireArrowHead>();
        if (arrowEnd)
        {
            arrows.Add(WireArrowHead.Create(terminals.End, endDirection, strokeWidth));
        }

        if (arrowStart)
        {
            arrows.Add(WireArrowHead.Create(terminals.Start, startDirection, strokeWidth));
        }

        var polyline = route.Path.Flatten(HitTestCurveSegments)[0];
        return new WireGeometry(terminals, route.Path, arrows, route.Midpoint, polyline, route.Path.FlatteningDeviation(HitTestCurveSegments));
    }

    // Ends facing each other closer than two gaps split the space between them, so short wires turn once in the middle instead of hooking back.
    private static double ElbowGapFor(WireTerminals terminals)
    {
        var direction = ShapePorts.Direction(terminals.StartSide);
        if (ShapePorts.Direction(terminals.EndSide) != -direction)
        {
            return ElbowGap;
        }

        var ahead = terminals.End - terminals.Start;
        var span = (ahead.X * direction.X) + (ahead.Y * direction.Y);
        return span > 0 ? Math.Min(ElbowGap, span / 2) : ElbowGap;
    }

    private static GeoPoint[] ElbowTurns(GeoPoint a, DiagramPortSide startSide, GeoPoint b, DiagramPortSide endSide)
    {
        var startDirection = ShapePorts.Direction(startSide);
        var endDirection = ShapePorts.Direction(endSide);
        var horizontalStart = ShapePorts.IsHorizontal(startSide);
        var horizontalEnd = ShapePorts.IsHorizontal(endSide);
        var midX = (a.X + b.X) / 2;
        var midY = (a.Y + b.Y) / 2;
        if (horizontalStart && horizontalEnd)
        {
            var fits = (midX - a.X) * startDirection.X >= 0 && (midX - b.X) * endDirection.X >= 0;
            return fits ? [new(midX, a.Y), new(midX, b.Y)] : [new(a.X, midY), new(b.X, midY)];
        }

        if (!horizontalStart && !horizontalEnd)
        {
            var fits = (midY - a.Y) * startDirection.Y >= 0 && (midY - b.Y) * endDirection.Y >= 0;
            return fits ? [new(a.X, midY), new(b.X, midY)] : [new(midX, a.Y), new(midX, b.Y)];
        }

        return horizontalStart ? [new(b.X, a.Y)] : [new(a.X, b.Y)];
    }

    private static WireRoute StraightRoute(WireTerminals t) =>
        new(new GeoPathBuilder().MoveTo(t.Start).LineTo(t.End).Build(), (t.Start + t.End) / 2);

    private static WireRoute ElbowRoute(WireTerminals t)
    {
        var points = ElbowPoints(t);
        return new WireRoute(RoundedPolyline(points, ElbowCornerRadius), PolylineMidpoint(points));
    }

    private static WireRoute CurvedRoute(WireTerminals t)
    {
        var handle = Math.Clamp(t.Start.DistanceTo(t.End) * CurveHandleRatio, CurveMinHandle, CurveMaxHandle);
        var control1 = t.Start + (ShapePorts.Direction(t.StartSide) * handle);
        var control2 = t.End + (ShapePorts.Direction(t.EndSide) * handle);
        var midpoint = (t.Start * BezierEndWeight) + (control1 * BezierControlWeight) + (control2 * BezierControlWeight) + (t.End * BezierEndWeight);
        var path = new GeoPathBuilder().MoveTo(t.Start).CubicTo(control1, control2, t.End).Build();
        return new WireRoute(path, midpoint);
    }
}
