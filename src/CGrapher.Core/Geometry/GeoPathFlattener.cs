namespace CGrapher.Core.Geometry;

/// <summary>Converts path commands into polylines for hit testing and measurements.</summary>
internal static class GeoPathFlattener
{
    private const double FullTurn = 2 * Math.PI;
    private const double Third = 1.0 / 3;

    // A smooth curve strays from its chord over a parameter step d by at most max|B''| d^2 / 8.
    private const double ChordErrorFactor = 1.0 / 8;

    public static IReadOnlyList<IReadOnlyList<GeoPoint>> Flatten(IReadOnlyList<GeoPathCommand> commands, int curveSegments)
    {
        ArgumentNullException.ThrowIfNull(commands);
        ArgumentOutOfRangeException.ThrowIfLessThan(curveSegments, 1);
        var subpaths = new List<IReadOnlyList<GeoPoint>>();
        List<GeoPoint>? current = null;
        foreach (var command in commands)
        {
            if (command is GeoMoveTo move)
            {
                current = [move.To];
                subpaths.Add(current);
                continue;
            }

            if (current is null)
            {
                throw new InvalidOperationException("A path must start with a MoveTo command.");
            }

            AppendCommand(current, command, curveSegments);
        }

        return subpaths;
    }

    /// <summary>Upper bound of how far the path strays from its flattening with the same number of segments per curve.</summary>
    public static double Deviation(IReadOnlyList<GeoPathCommand> commands, int curveSegments)
    {
        ArgumentNullException.ThrowIfNull(commands);
        ArgumentOutOfRangeException.ThrowIfLessThan(curveSegments, 1);
        var worst = 0.0;
        GeoPoint? current = null;
        var subpathStart = default(GeoPoint);
        foreach (var command in commands)
        {
            if (command is GeoMoveTo move)
            {
                current = move.To;
                subpathStart = move.To;
                continue;
            }

            if (current is not { } from)
            {
                throw new InvalidOperationException("A path must start with a MoveTo command.");
            }

            worst = Math.Max(worst, CommandDeviation(from, command, curveSegments));
            current = command is GeoClose ? subpathStart : EndOf(command);
        }

        return worst;
    }

    private static GeoPoint EndOf(GeoPathCommand command) => command switch
    {
        GeoLineTo line => line.To,
        GeoQuadTo quad => quad.To,
        GeoCubicTo cubic => cubic.To,
        GeoArcTo arc => arc.To,
        _ => throw new InvalidOperationException($"Unsupported path command {command.GetType().Name}."),
    };

    private static double CommandDeviation(GeoPoint from, GeoPathCommand command, int segments) => command switch
    {
        GeoLineTo or GeoClose => 0,
        GeoQuadTo quad => QuadDeviation(from, quad, segments),
        GeoCubicTo cubic => CubicDeviation(from, cubic, segments),
        GeoArcTo arc => ArcDeviation(from, arc, segments),
        _ => throw new InvalidOperationException($"Unsupported path command {command.GetType().Name}."),
    };

    // A quadratic's second derivative is constant, so the chord error bound needs no sampling.
    private static double QuadDeviation(GeoPoint from, GeoQuadTo quad, int segments)
    {
        var step = 1.0 / segments;
        var secondDerivative = (from - (quad.Control * 2) + quad.To) * 2;
        return secondDerivative.Length * step * step * ChordErrorFactor;
    }

    // Each piece is itself a cubic inside the hull of its control points, so its farther inner control point bounds its distance from the chord.
    private static double CubicDeviation(GeoPoint from, GeoCubicTo cubic, int segments)
    {
        var worst = 0.0;
        var step = 1.0 / segments;
        var start = from;
        var startTangent = CubicTangent(from, cubic, 0);
        for (var i = 1; i <= segments; i++)
        {
            var t = (double)i / segments;
            var end = CubicPoint(from, cubic, t);
            var endTangent = CubicTangent(from, cubic, t);
            var control1 = start + (startTangent * (step * Third));
            var control2 = end - (endTangent * (step * Third));
            worst = Math.Max(worst, Math.Max(GeoMath.DistanceToSegment(control1, start, end), GeoMath.DistanceToSegment(control2, start, end)));
            (start, startTangent) = (end, endTangent);
        }

        return worst;
    }

    private static double ArcDeviation(GeoPoint from, GeoArcTo arc, int segments)
    {
        if (!TryResolveArc(from, arc, out var shape))
        {
            return 0;
        }

        var step = Math.Abs(shape.Sweep) / segments;
        return Math.Max(shape.RadiusX, shape.RadiusY) * step * step * ChordErrorFactor;
    }

    private static GeoPoint QuadPoint(GeoPoint from, GeoQuadTo quad, double t)
    {
        var u = 1 - t;
        return (from * (u * u)) + (quad.Control * (2 * u * t)) + (quad.To * (t * t));
    }

    private static GeoPoint CubicPoint(GeoPoint from, GeoCubicTo cubic, double t)
    {
        var u = 1 - t;
        return (from * (u * u * u)) + (cubic.Control1 * (3 * u * u * t)) + (cubic.Control2 * (3 * u * t * t)) + (cubic.To * (t * t * t));
    }

    private static GeoPoint CubicTangent(GeoPoint from, GeoCubicTo cubic, double t)
    {
        var u = 1 - t;
        return (((cubic.Control1 - from) * (u * u)) + ((cubic.Control2 - cubic.Control1) * (2 * u * t)) + ((cubic.To - cubic.Control2) * (t * t))) * 3;
    }

    private static void AppendCommand(List<GeoPoint> points, GeoPathCommand command, int segments)
    {
        switch (command)
        {
            case GeoLineTo line:
                points.Add(line.To);
                break;
            case GeoQuadTo quad:
                AppendQuad(points, quad, segments);
                break;
            case GeoCubicTo cubic:
                AppendCubic(points, cubic, segments);
                break;
            case GeoArcTo arc:
                AppendArc(points, arc, segments);
                break;
            case GeoClose:
                points.Add(points[0]);
                break;
            default:
                throw new InvalidOperationException($"Unsupported path command {command.GetType().Name}.");
        }
    }

    private static void AppendQuad(List<GeoPoint> points, GeoQuadTo quad, int segments)
    {
        var from = points[^1];
        for (var i = 1; i <= segments; i++)
        {
            points.Add(QuadPoint(from, quad, (double)i / segments));
        }
    }

    private static void AppendCubic(List<GeoPoint> points, GeoCubicTo cubic, int segments)
    {
        var from = points[^1];
        for (var i = 1; i <= segments; i++)
        {
            points.Add(CubicPoint(from, cubic, (double)i / segments));
        }
    }

    private static void AppendArc(List<GeoPoint> points, GeoArcTo arc, int segments)
    {
        if (!TryResolveArc(points[^1], arc, out var shape))
        {
            points.Add(arc.To);
            return;
        }

        for (var i = 1; i < segments; i++)
        {
            var angle = shape.StartAngle + (shape.Sweep * i / segments);
            points.Add(new GeoPoint(shape.Center.X + (shape.RadiusX * Math.Cos(angle)), shape.Center.Y + (shape.RadiusY * Math.Sin(angle))));
        }

        points.Add(arc.To);
    }

    // Endpoint-to-centre conversion from the SVG implementation notes; the shapes never rotate their arcs.
    private static bool TryResolveArc(GeoPoint from, GeoArcTo arc, out ArcShape shape)
    {
        var rx = Math.Abs(arc.RadiusX);
        var ry = Math.Abs(arc.RadiusY);
        if (rx == 0 || ry == 0 || from == arc.To)
        {
            shape = default;
            return false;
        }

        var half = (from - arc.To) / 2;
        var lambda = ((half.X * half.X) / (rx * rx)) + ((half.Y * half.Y) / (ry * ry));
        if (lambda > 1)
        {
            rx *= Math.Sqrt(lambda);
            ry *= Math.Sqrt(lambda);
        }

        var numerator = (rx * rx * ry * ry) - (rx * rx * half.Y * half.Y) - (ry * ry * half.X * half.X);
        var denominator = (rx * rx * half.Y * half.Y) + (ry * ry * half.X * half.X);
        var coefficient = Math.Sqrt(Math.Max(0, numerator / denominator));
        if (arc.IsLargeArc == arc.IsClockwise)
        {
            coefficient = -coefficient;
        }

        var centerOffset = new GeoPoint(coefficient * rx * half.Y / ry, -coefficient * ry * half.X / rx);
        var startVector = new GeoPoint((half.X - centerOffset.X) / rx, (half.Y - centerOffset.Y) / ry);
        var endVector = new GeoPoint((-half.X - centerOffset.X) / rx, (-half.Y - centerOffset.Y) / ry);
        var center = centerOffset + ((from + arc.To) / 2);
        shape = new ArcShape(center, rx, ry, Math.Atan2(startVector.Y, startVector.X), SweepAngle(startVector, endVector, arc.IsClockwise));
        return true;
    }

    private static double SweepAngle(GeoPoint start, GeoPoint end, bool isClockwise)
    {
        var sweep = Math.Atan2((start.X * end.Y) - (start.Y * end.X), (start.X * end.X) + (start.Y * end.Y));
        if (!isClockwise && sweep > 0)
        {
            return sweep - FullTurn;
        }

        if (isClockwise && sweep < 0)
        {
            return sweep + FullTurn;
        }

        return sweep;
    }

    private readonly record struct ArcShape(GeoPoint Center, double RadiusX, double RadiusY, double StartAngle, double Sweep);
}
