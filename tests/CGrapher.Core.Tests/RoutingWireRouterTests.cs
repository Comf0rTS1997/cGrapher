using CGrapher.Core.Geometry;
using CGrapher.Core.Model;
using CGrapher.Core.Routing;
using static CGrapher.Core.Tests.TestDiagrams;

namespace CGrapher.Core.Tests;

public sealed class RoutingWireRouterTests
{
    private readonly DiagramDocument document = Document([Rect("a", 0, 0, 100, 50), Rect("b", 300, 0, 100, 50)]);

    [Fact]
    public void AutomaticSidesFaceEachOther()
    {
        var terminals = WireRouter.ResolveTerminals(document, Attached("a"), Attached("b"));

        Assert.Equal(new WireTerminals(new GeoPoint(100, 25), DiagramPortSide.East, new GeoPoint(300, 25), DiagramPortSide.West), terminals);
    }

    [Fact]
    public void FixedTargetSideSteersTheAutomaticStartSide()
    {
        var below = Document([Rect("a", 0, 0, 100, 50), Rect("b", 300, 300, 100, 50)]);

        var terminals = WireRouter.ResolveTerminals(below, Attached("a"), Attached("b", DiagramPortSide.West));

        Assert.Equal(DiagramPortSide.South, terminals.StartSide);
        Assert.Equal(DiagramPortSide.West, terminals.EndSide);
    }

    [Fact]
    public void LooseEndAtTheFarSidePointsBackToTheNode()
    {
        var terminals = WireRouter.ResolveTerminals(document, Attached("a"), Loose(300, 200));

        Assert.Equal(new WireTerminals(new GeoPoint(50, 50), DiagramPortSide.South, new GeoPoint(300, 200), DiagramPortSide.West), terminals);
    }

    [Fact]
    public void LooseEndAtTheNearSidePointsBackToTheNode()
    {
        var terminals = WireRouter.ResolveTerminals(document, Loose(300, 200), Attached("a"));

        Assert.Equal(new WireTerminals(new GeoPoint(300, 200), DiagramPortSide.West, new GeoPoint(50, 50), DiagramPortSide.South), terminals);
    }

    [Fact]
    public void TwoLooseEndsFaceEachOther()
    {
        var terminals = WireRouter.ResolveTerminals(document, Loose(0, 0), Loose(100, 10));

        Assert.Equal(DiagramPortSide.East, terminals.StartSide);
        Assert.Equal(DiagramPortSide.West, terminals.EndSide);
    }

    [Fact]
    public void LooseEndsFaceEachOtherAlongTheLongerAxisWithTiesGoingHorizontal()
    {
        var wide = WireRouter.ResolveTerminals(document, Loose(0, 0), Loose(200, 100));
        var tall = WireRouter.ResolveTerminals(document, Loose(0, 0), Loose(50, -200));
        var tie = WireRouter.ResolveTerminals(document, Loose(100, 100), Loose(0, 0));

        Assert.Equal(new WireTerminals(new GeoPoint(0, 0), DiagramPortSide.East, new GeoPoint(200, 100), DiagramPortSide.West), wide);
        Assert.Equal(new WireTerminals(new GeoPoint(0, 0), DiagramPortSide.North, new GeoPoint(50, -200), DiagramPortSide.South), tall);
        Assert.Equal((DiagramPortSide.West, DiagramPortSide.East), (tie.StartSide, tie.EndSide));
    }

    [Fact]
    public void LooseWiresRouteAsAZElbowAnSCurveOrAStraightLine()
    {
        var wide = WireRouter.ResolveTerminals(document, Loose(0, 0), Loose(200, 100));
        var tall = WireRouter.ResolveTerminals(document, Loose(0, 0), Loose(50, 200));
        var handle = Math.Sqrt(50_000) * .45;

        var curve = Assert.IsType<GeoCubicTo>(WireRouter.Route(DiagramRouting.Curved, wide).Path.Commands[1]);

        AssertPoints([new(0, 0), new(22, 0), new(100, 0), new(100, 100), new(178, 100), new(200, 100)], WireRouter.ElbowPoints(wide));
        AssertPoints([new(0, 0), new(0, 22), new(0, 100), new(50, 100), new(50, 178), new(50, 200)], WireRouter.ElbowPoints(tall));
        AssertPoint(handle, 0, curve.Control1);
        AssertPoint(200 - handle, 100, curve.Control2);
        Assert.Equal("M0 0L200 100", WireRouter.Route(DiagramRouting.Straight, wide).Path.ToSvgData());
    }

    [Theory]
    [InlineData(DiagramRouting.Elbow)]
    [InlineData(DiagramRouting.Curved)]
    [InlineData(DiagramRouting.Straight)]
    public void FreeWiresBuildInEveryRoutingWithArrowsOnTheirLooseEnds(DiagramRouting routing)
    {
        var wire = Wire("w", Loose(0, 0), Loose(50, 200)) with
        {
            Routing = routing,
            ArrowStart = true,
        };
        var pullBack = WireRouter.ArrowInset * WireArrowHead.Length(wire.Width);

        var geometry = WireRouter.Build(document, wire);

        Assert.Equal(new WireTerminals(new GeoPoint(0, 0), DiagramPortSide.South, new GeoPoint(50, 200), DiagramPortSide.North), geometry.Terminals);
        Assert.Equal([new GeoPoint(50, 200), new GeoPoint(0, 0)], geometry.ArrowHeads.Select(arrow => arrow.Tip));
        Assert.Equal(pullBack, geometry.Polyline[0].DistanceTo(new GeoPoint(0, 0)), 9);
        Assert.Equal(pullBack, geometry.Polyline[^1].DistanceTo(new GeoPoint(50, 200)), 9);
        Assert.All(geometry.Polyline, point => Assert.True(double.IsFinite(point.X) && double.IsFinite(point.Y)));
    }

    [Fact]
    public void ElbowBetweenFacingHorizontalPortsTurnsAtTheMiddle()
    {
        var points = WireRouter.ElbowPoints(new WireTerminals(new(100, 25), DiagramPortSide.East, new(300, 125), DiagramPortSide.West));

        AssertPoints([new(100, 25), new(122, 25), new(200, 25), new(200, 125), new(278, 125), new(300, 125)], points);
    }

    [Fact]
    public void ElbowBetweenHorizontalPortsFallsBackToAHorizontalMiddleRun()
    {
        var points = WireRouter.ElbowPoints(new WireTerminals(new(100, 25), DiagramPortSide.East, new(-200, 225), DiagramPortSide.East));

        AssertPoints([new(100, 25), new(122, 25), new(122, 125), new(-178, 125), new(-178, 225), new(-200, 225)], points);
    }

    [Fact]
    public void ElbowBetweenFacingVerticalPortsTurnsAtTheMiddle()
    {
        var points = WireRouter.ElbowPoints(new WireTerminals(new(50, 50), DiagramPortSide.South, new(250, 200), DiagramPortSide.North));

        AssertPoints([new(50, 50), new(50, 72), new(50, 125), new(250, 125), new(250, 178), new(250, 200)], points);
    }

    [Fact]
    public void ElbowBetweenVerticalPortsFallsBackToAVerticalMiddleRun()
    {
        var points = WireRouter.ElbowPoints(new WireTerminals(new(50, 250), DiagramPortSide.South, new(150, 0), DiagramPortSide.North));

        AssertPoints([new(50, 250), new(50, 272), new(100, 272), new(100, -22), new(150, -22), new(150, 0)], points);
    }

    [Fact]
    public void ElbowBetweenCloseFacingEndsSplitsTheGapAndTurnsOnceInTheMiddle()
    {
        var horizontal = WireRouter.ElbowPoints(new WireTerminals(new(40, 0), DiagramPortSide.East, new(75, 25), DiagramPortSide.West));
        var vertical = WireRouter.ElbowPoints(new WireTerminals(new(0, 30), DiagramPortSide.North, new(20, 0), DiagramPortSide.South));

        AssertPoints([new(40, 0), new(57.5, 0), new(57.5, 0), new(57.5, 25), new(57.5, 25), new(75, 25)], horizontal);
        AssertPoints([new(0, 30), new(0, 15), new(0, 15), new(20, 15), new(20, 15), new(20, 0)], vertical);
    }

    [Fact]
    public void ElbowFromHorizontalToVerticalHasOneTurn()
    {
        var points = WireRouter.ElbowPoints(new WireTerminals(new(100, 25), DiagramPortSide.East, new(350, 200), DiagramPortSide.North));

        AssertPoints([new(100, 25), new(122, 25), new(350, 25), new(350, 178), new(350, 200)], points);
    }

    [Fact]
    public void ElbowFromVerticalToHorizontalHasOneTurn()
    {
        var points = WireRouter.ElbowPoints(new WireTerminals(new(50, 50), DiagramPortSide.South, new(300, 200), DiagramPortSide.West));

        AssertPoints([new(50, 50), new(50, 72), new(50, 200), new(278, 200), new(300, 200)], points);
    }

    [Fact]
    public void RoundedPolylineCutsCornersWithQuadratics()
    {
        var path = WireRouter.RoundedPolyline([new(0, 0), new(100, 0), new(100, 100)], 10);

        Assert.Equal("M0 0L90 0Q100 0 100 10L100 100", path.ToSvgData());
    }

    [Fact]
    public void RoundedPolylineDropsNearDuplicatesAndLimitsRadiusToHalfSegments()
    {
        var path = WireRouter.RoundedPolyline([new(0, 0), new(0.3, 0), new(10, 0), new(10, 10)], 10);

        Assert.Equal("M0 0L5 0Q10 0 10 5L10 10", path.ToSvgData());
    }

    [Fact]
    public void PolylineMidpointHalvesTheLength()
    {
        AssertPoint(10, 0, WireRouter.PolylineMidpoint([new(0, 0), new(10, 0), new(10, 10)]));
        AssertPoint(10, 5, WireRouter.PolylineMidpoint([new(0, 0), new(10, 0), new(10, 20)]));
        AssertPoint(3, 3, WireRouter.PolylineMidpoint([new(3, 3)]));
    }

    [Fact]
    public void StraightEndArrowPullsTheLineBackAndPointsAlongIt()
    {
        var geometry = WireRouter.Build(DiagramRouting.Straight, 2, false, true, Terminals());

        Assert.Equal("M100 25L290.9 25", geometry.Path.ToSvgData());
        var arrow = Assert.Single(geometry.ArrowHeads);
        AssertPoint(300, 25, arrow.Tip);
        AssertPoint(287, 31.5, arrow.Left);
        AssertPoint(289.86, 25, arrow.Notch);
        AssertPoint(287, 18.5, arrow.Right);
    }

    [Fact]
    public void ElbowArrowsFollowThePortDirectionsAtBothEnds()
    {
        var geometry = WireRouter.Build(DiagramRouting.Elbow, 2, true, true, Terminals());

        var start = Assert.IsType<GeoMoveTo>(geometry.Path.Commands[0]).To;
        AssertPoint(109.1, 25, start);
        Assert.Equal(2, geometry.ArrowHeads.Count);
        AssertPoint(300, 25, geometry.ArrowHeads[0].Tip);
        AssertPoint(100, 25, geometry.ArrowHeads[1].Tip);
        AssertPoint(113, 18.5, geometry.ArrowHeads[1].Left);
        AssertPoint(290.9, 25, geometry.Polyline[^1]);
    }

    [Fact]
    public void ArrowLengthGrowsWithStrokeWidth()
    {
        Assert.Equal(13, WireArrowHead.Length(2));
        Assert.Equal(21, WireArrowHead.Length(6));
    }

    [Fact]
    public void CurvedRouteUsesDistanceScaledHandlesAndBezierMidpoint()
    {
        var geometry = WireRouter.Build(DiagramRouting.Curved, 2, false, false, Terminals());

        Assert.Equal("M100 25C190 25 210 25 300 25", geometry.Path.ToSvgData());
        AssertPoint(200, 25, geometry.LabelAnchor);
    }

    [Fact]
    public void CurveHandlesAreClampedForShortAndLongWires()
    {
        var shortWire = WireRouter.Route(DiagramRouting.Curved, new WireTerminals(new(0, 0), DiagramPortSide.East, new(10, 0), DiagramPortSide.West));
        var longWire = WireRouter.Route(DiagramRouting.Curved, new WireTerminals(new(0, 0), DiagramPortSide.South, new(1000, 0), DiagramPortSide.South));

        Assert.Equal(new GeoPoint(24, 0), Assert.IsType<GeoCubicTo>(shortWire.Path.Commands[1]).Control1);
        Assert.Equal(new GeoPoint(0, 180), Assert.IsType<GeoCubicTo>(longWire.Path.Commands[1]).Control1);
    }

    [Fact]
    public void LabelSitsInAFixedBoxAtTheMidpoint()
    {
        var geometry = WireRouter.Build(DiagramRouting.Straight, 2, false, false, Terminals());

        AssertPoint(200, 25, geometry.LabelAnchor);
        AssertRect(90, 11, 220, 28, geometry.LabelBounds(DiagramTextMetrics.Default.WireChip(DiagramTextStyle.Plain)));
    }

    [Fact]
    public void LabelBoxScalesWithTheWireChip()
    {
        var geometry = WireRouter.Build(DiagramRouting.Straight, 2, false, false, Terminals());
        var ownSize = DiagramTextMetrics.Default.WireChip(DiagramTextStyle.Plain with { FontSize = 24 });
        var largerDefault = new DiagramTextMetrics(DiagramTextMetrics.DefaultFontFamily, 2 * DiagramTextMetrics.DefaultFontSize).WireChip(DiagramTextStyle.Plain);

        AssertRect(-20, -3, 440, 56, geometry.LabelBounds(ownSize));
        AssertRect(-20, -3, 440, 56, geometry.LabelBounds(largerDefault));
    }

    [Fact]
    public void DistanceToWireUsesTheFlattenedStroke()
    {
        var geometry = WireRouter.Build(DiagramRouting.Elbow, 2, false, false, new WireTerminals(new(0, 0), DiagramPortSide.East, new(200, 100), DiagramPortSide.West));

        Assert.Equal(0, geometry.DistanceTo(new GeoPoint(100, 50)), 9);
        Assert.Equal(5, geometry.DistanceTo(new GeoPoint(105, 50)), 9);
        Assert.True(geometry.DistanceTo(new GeoPoint(150, 0)) > 20);
    }

    [Fact]
    public void WireToAMissingNodeFailsLoudly()
    {
        Assert.Throws<KeyNotFoundException>(() => WireRouter.ResolveTerminals(document, Attached("a"), Attached("missing")));
    }

    private static WireTerminals Terminals() => new(new GeoPoint(100, 25), DiagramPortSide.East, new GeoPoint(300, 25), DiagramPortSide.West);
}
