using CGrapher.Core.Geometry;

namespace CGrapher.App.Export;

/// <summary>One cubic Bezier segment, starting where the previous segment ended.</summary>
public readonly record struct ExportCubicSegment(GeoPoint Control1, GeoPoint Control2, GeoPoint End);

/// <summary>Converts arcs and quadratic curves into cubic Beziers, the only curves PDF paths have.</summary>
public static class ExportBezierCurves
{
    private const double QuarterTurn = Math.PI / 2;
    private const double FullTurn = 2 * Math.PI;
    private const double TwoThirds = 2.0 / 3.0;
    private const double FourThirds = 4.0 / 3.0;
    private const double QuarterOfSweep = 4;

    /// <summary>The cubic with the same shape as a quadratic curve from the start point.</summary>
    public static ExportCubicSegment FromQuadratic(GeoPoint from, GeoPoint control, GeoPoint to) =>
        new(from + ((control - from) * TwoThirds), to + ((control - to) * TwoThirds), to);

    /// <summary>Cubics through an SVG-style arc from the start point, a quarter turn at most each; degenerate arcs become a straight segment.</summary>
    public static IReadOnlyList<ExportCubicSegment> FromArc(GeoPoint from, GeoArcTo arc)
    {
        ArgumentNullException.ThrowIfNull(arc);
        var rx = Math.Abs(arc.RadiusX);
        var ry = Math.Abs(arc.RadiusY);
        if (rx == 0 || ry == 0 || from == arc.To)
        {
            return new[] { new ExportCubicSegment(from, arc.To, arc.To) };
        }

        var (center, radiusX, radiusY, startAngle, sweep) = Ellipse(from, arc, rx, ry);
        var count = Math.Max(1, (int)Math.Ceiling(Math.Abs(sweep) / QuarterTurn));
        var step = sweep / count;
        var handle = FourThirds * Math.Tan(step / QuarterOfSweep);
        var segments = new ExportCubicSegment[count];
        for (var i = 0; i < count; i++)
        {
            var a1 = startAngle + (step * i);
            var a2 = a1 + step;
            var start = PointAt(center, radiusX, radiusY, a1);
            var end = i == count - 1 ? arc.To : PointAt(center, radiusX, radiusY, a2);
            segments[i] = new ExportCubicSegment(start + (Tangent(radiusX, radiusY, a1) * handle), end - (Tangent(radiusX, radiusY, a2) * handle), end);
        }

        return segments;
    }

    // Endpoint-to-centre conversion from the SVG implementation notes, as GeoPathFlattener does it; the shapes never rotate their arcs.
    private static (GeoPoint Center, double RadiusX, double RadiusY, double StartAngle, double Sweep) Ellipse(GeoPoint from, GeoArcTo arc, double rx, double ry)
    {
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
        var center = centerOffset + ((from + arc.To) / 2);
        var startVector = new GeoPoint((half.X - centerOffset.X) / rx, (half.Y - centerOffset.Y) / ry);
        var endVector = new GeoPoint((-half.X - centerOffset.X) / rx, (-half.Y - centerOffset.Y) / ry);
        return (center, rx, ry, Math.Atan2(startVector.Y, startVector.X), SweepAngle(startVector, endVector, arc.IsClockwise));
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

    private static GeoPoint PointAt(GeoPoint center, double rx, double ry, double angle) =>
        new(center.X + (rx * Math.Cos(angle)), center.Y + (ry * Math.Sin(angle)));

    private static GeoPoint Tangent(double rx, double ry, double angle) => new(-rx * Math.Sin(angle), ry * Math.Cos(angle));
}
