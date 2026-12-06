namespace CGrapher.Core.Geometry;

/// <summary>Small numeric helpers shared by geometry, snapping and colour code.</summary>
public static class GeoMath
{
    private const double Half = 0.5;

    /// <summary>Rounds halves toward positive infinity, matching the design prototype's rounding.</summary>
    public static double RoundHalfUp(double value) => Math.Floor(value + Half);

    public static double DistanceToSegment(GeoPoint point, GeoPoint start, GeoPoint end)
    {
        var segment = end - start;
        var lengthSquared = (segment.X * segment.X) + (segment.Y * segment.Y);
        if (lengthSquared == 0)
        {
            return point.DistanceTo(start);
        }

        var t = (((point.X - start.X) * segment.X) + ((point.Y - start.Y) * segment.Y)) / lengthSquared;
        return point.DistanceTo(start + (segment * Math.Clamp(t, 0, 1)));
    }

    /// <summary>Shortest distance from the point to any segment of the polyline.</summary>
    public static double DistanceToPolyline(GeoPoint point, IReadOnlyList<GeoPoint> polyline)
    {
        ArgumentNullException.ThrowIfNull(polyline);
        if (polyline.Count == 0)
        {
            return double.PositiveInfinity;
        }

        if (polyline.Count == 1)
        {
            return point.DistanceTo(polyline[0]);
        }

        var best = double.PositiveInfinity;
        for (var i = 1; i < polyline.Count; i++)
        {
            best = Math.Min(best, DistanceToSegment(point, polyline[i - 1], polyline[i]));
        }

        return best;
    }
}
