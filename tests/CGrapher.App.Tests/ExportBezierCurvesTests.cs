using CGrapher.App.Export;
using CGrapher.Core.Geometry;

namespace CGrapher.App.Tests;

public sealed class ExportBezierCurvesTests
{
    private const double Radius = 10;
    private const double Precision = 1e-9;

    // A quarter-circle cubic strays at most 0.03 % of the radius from the circle.
    private const double CircleTolerance = Radius * 3e-4;

    [Fact]
    public void AQuarterArcIsOneCubicEndingExactlyAtTheArcEnd()
    {
        var segments = ExportBezierCurves.FromArc(new GeoPoint(Radius, 0), new GeoArcTo(new GeoPoint(0, Radius), Radius, Radius, false, true));

        var segment = Assert.Single(segments);
        Assert.Equal(new GeoPoint(0, Radius), segment.End);
        AssertOnCircle(new GeoPoint(0, 0), new GeoPoint(Radius, 0), segment);
    }

    [Fact]
    public void ALargeArcIsSplitIntoQuarterTurnsThatStayOnTheCircle()
    {
        var start = new GeoPoint(Radius, 0);
        var segments = ExportBezierCurves.FromArc(start, new GeoArcTo(new GeoPoint(0, -Radius), Radius, Radius, true, true));

        Assert.Equal(3, segments.Count);
        var from = start;
        foreach (var segment in segments)
        {
            AssertOnCircle(new GeoPoint(0, 0), from, segment);
            from = segment.End;
        }

        Assert.Equal(new GeoPoint(0, -Radius), from);
    }

    [Fact]
    public void TheSweepDirectionPicksTheSideOfTheChord()
    {
        var start = new GeoPoint(-Radius, 0);
        var end = new GeoPoint(Radius, 0);

        var clockwise = ExportBezierCurves.FromArc(start, new GeoArcTo(end, Radius, Radius, false, true));
        var counterClockwise = ExportBezierCurves.FromArc(start, new GeoArcTo(end, Radius, Radius, false, false));

        // On a y-down surface clockwise from the left goes over the top, where y is negative.
        Assert.True(Middle(start, clockwise[0]).Y < 0);
        Assert.True(Middle(start, counterClockwise[0]).Y > 0);
    }

    [Fact]
    public void AnArcWithoutRadiusIsAStraightSegment()
    {
        var segment = Assert.Single(ExportBezierCurves.FromArc(new GeoPoint(0, 0), new GeoArcTo(new GeoPoint(4, 2), 0, Radius, false, true)));

        Assert.Equal(new ExportCubicSegment(new GeoPoint(0, 0), new GeoPoint(4, 2), new GeoPoint(4, 2)), segment);
    }

    [Fact]
    public void AQuadraticCurveKeepsItsShapeAsACubic()
    {
        var from = new GeoPoint(0, 0);
        var control = new GeoPoint(3, 6);
        var to = new GeoPoint(6, 0);

        var cubic = ExportBezierCurves.FromQuadratic(from, control, to);

        // Both curves pass through the same middle point: (from + 2 control + to) / 4.
        var quadraticMiddle = (from + (control * 2) + to) / 4;
        Assert.Equal(quadraticMiddle.X, Middle(from, cubic).X, Precision);
        Assert.Equal(quadraticMiddle.Y, Middle(from, cubic).Y, Precision);
    }

    private static GeoPoint Middle(GeoPoint from, ExportCubicSegment segment) =>
        (from + (segment.Control1 * 3) + (segment.Control2 * 3) + segment.End) / 8;

    private static void AssertOnCircle(GeoPoint center, GeoPoint from, ExportCubicSegment segment)
    {
        Assert.Equal(Radius, Middle(from, segment).DistanceTo(center), CircleTolerance);
    }
}
