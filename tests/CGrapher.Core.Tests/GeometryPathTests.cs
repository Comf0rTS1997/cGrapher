using CGrapher.Core.Geometry;
using CGrapher.Core.Model;
using static CGrapher.Core.Tests.TestDiagrams;

namespace CGrapher.Core.Tests;

public sealed class GeometryPathTests
{
    private const int CoarseSegments = 8;
    private const int FineSegments = 32;
    private const int DenseSegments = 4096;

    // The bound comes from control points, so it may overshoot the real stray, but not wildly.
    private const double LooseBoundFactor = 4;

    [Fact]
    public void SvgDataUsesInvariantShortestNumbersAndNoNegativeZero()
    {
        var path = new GeoPathBuilder().MoveTo(-0.0, 1.5).LineTo(0.1 + 0.2, 2).QuadTo(new GeoPoint(1, 2), new GeoPoint(3, 4)).Close().Build();

        Assert.Equal("M0 1.5L0.30000000000000004 2Q1 2 3 4Z", path.ToSvgData());
    }

    [Fact]
    public void FlattenedEllipseStaysOnTheEllipse()
    {
        var subpaths = ShapeOutline.Build(DiagramNodeKind.Ellipse, 150, 90).Flatten(16);

        var points = Assert.Single(subpaths);
        AssertPoint(0, 45, points[0]);
        AssertPoint(0, 45, points[^1]);
        foreach (var point in points)
        {
            var normalized = Math.Pow((point.X - 75) / 75, 2) + Math.Pow((point.Y - 45) / 45, 2);
            Assert.Equal(1, normalized, 9);
        }
    }

    [Fact]
    public void ClockwiseCylinderTopPassesOverTheTopAndRimUnderIt()
    {
        var body = ShapeOutline.Build(DiagramNodeKind.Cylinder, 120, 110).Flatten(16)[0];
        var rim = ShapeOutline.CylinderRim(120, 110).Flatten(16)[0];

        AssertPoint(60, 0, body[8]);
        AssertPoint(60, 24, rim[8]);
    }

    [Fact]
    public void QuadraticSegmentsAreSampledEvenlyInT()
    {
        var points = new GeoPathBuilder().MoveTo(0, 0).QuadTo(new GeoPoint(10, 0), new GeoPoint(10, 10)).Build().Flatten(2)[0];

        AssertPoints([new(0, 0), new(7.5, 2.5), new(10, 10)], points);
    }

    [Fact]
    public void FlattenRequiresAStartingMove()
    {
        var path = new GeoPathBuilder().LineTo(1, 1).Build();

        Assert.Throws<InvalidOperationException>(() => path.Flatten(4));
    }

    [Fact]
    public void RectContainmentIsInclusiveAndIntersectionIsStrict()
    {
        var box = new GeoRect(0, 0, 100, 50);

        Assert.True(box.Contains(new GeoPoint(100, 50)));
        Assert.False(box.Contains(new GeoPoint(100.01, 50)));
        Assert.True(box.Contains(new GeoRect(0, 0, 100, 50)));
        Assert.False(box.Intersects(new GeoRect(100, 0, 10, 10)));
        Assert.True(box.Intersects(new GeoRect(99, 49, 10, 10)));
    }

    [Fact]
    public void RectIntersectionIsTheOverlapOrNull()
    {
        var box = new GeoRect(0, 0, 100, 50);

        Assert.Equal(new GeoRect(50, 25, 50, 25), box.Intersection(new GeoRect(50, 25, 200, 200)));
        Assert.Null(box.Intersection(new GeoRect(100, 0, 10, 10)));
        Assert.Null(box.Intersection(new GeoRect(300, 300, 10, 10)));
    }

    [Fact]
    public void UnionAndCornersNormalise()
    {
        Assert.Null(GeoRect.Union([]));
        var union = GeoRect.Union([new GeoRect(10, 10, 10, 10), new GeoRect(-5, 30, 5, 5)]);
        AssertRect(-5, 10, 25, 25, union!.Value);
        AssertRect(2, 3, 8, 7, GeoRect.FromCorners(new GeoPoint(10, 3), new GeoPoint(2, 10)));
    }

    [Fact]
    public void DistanceToSegmentClampsToTheEnds()
    {
        Assert.Equal(5, GeoMath.DistanceToSegment(new GeoPoint(5, 5), new GeoPoint(0, 0), new GeoPoint(10, 0)), 9);
        Assert.Equal(5, GeoMath.DistanceToSegment(new GeoPoint(-3, 4), new GeoPoint(0, 0), new GeoPoint(10, 0)), 9);
        Assert.Equal(5, GeoMath.DistanceToSegment(new GeoPoint(3, 4), new GeoPoint(0, 0), new GeoPoint(0, 0)), 9);
    }

    [Theory]
    [InlineData(14.9, 15)]
    [InlineData(2.5, 3)]
    [InlineData(-2.5, -2)]
    [InlineData(-2.6, -3)]
    public void RoundHalfUpMatchesTheDesignRounding(double value, double expected)
    {
        Assert.Equal(expected, GeoMath.RoundHalfUp(value));
    }

    [Fact]
    public void StraightPathsFlattenWithoutDeviation()
    {
        var path = new GeoPathBuilder().MoveTo(0, 0).LineTo(100, 0).LineTo(100, 50).Close().Build();

        Assert.Equal(0, path.FlatteningDeviation(CoarseSegments));
    }

    [Fact]
    public void ACollinearCurveFlattensWithoutDeviation()
    {
        var path = new GeoPathBuilder().MoveTo(0, 0).CubicTo(new GeoPoint(180, 0), new GeoPoint(99820, 0), new GeoPoint(100000, 0)).Build();

        Assert.Equal(0, path.FlatteningDeviation(CoarseSegments), 9);
    }

    [Theory]
    [InlineData(CoarseSegments)]
    [InlineData(FineSegments)]
    public void DeviationBoundsHowFarEveryCurveStraysFromItsPolyline(int segments)
    {
        var paths = new[]
        {
            new GeoPathBuilder().MoveTo(0, 0).CubicTo(new GeoPoint(180, 0), new GeoPoint(-180, 100000), new GeoPoint(0, 100000)).Build(),
            new GeoPathBuilder().MoveTo(0, 0).QuadTo(new GeoPoint(300, 0), new GeoPoint(300, 300)).Build(),
            new GeoPathBuilder().MoveTo(0, 50).ArcTo(200, 50, 100, 50, false, true).Build(),
            ShapeOutline.Build(DiagramNodeKind.Cylinder, 120, 110),
        };

        foreach (var path in paths)
        {
            var polyline = path.Flatten(segments)[0];
            var bound = path.FlatteningDeviation(segments);
            var worst = path.Flatten(DenseSegments)[0].Max(point => GeoMath.DistanceToPolyline(point, polyline));

            Assert.True(worst <= bound + 1e-9, $"Bound {bound} misses a stray of {worst}.");
            Assert.True(bound < worst * LooseBoundFactor, $"Bound {bound} is far above the real stray of {worst}.");
        }
    }
}
