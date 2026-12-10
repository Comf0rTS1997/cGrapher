using CGrapher.Core.Geometry;
using CGrapher.Core.HitTesting;
using CGrapher.Core.Model;
using CGrapher.Core.Routing;
using CGrapher.Core.Sections;
using CGrapher.Core.Spatial;
using static CGrapher.Core.Tests.TestDiagrams;

namespace CGrapher.Core.Tests;

public sealed class HitTestingTests
{
    private const int Seed = 412;
    private const int ProbeCount = 3000;
    private const double ProbeSpan = 3000;
    private const double MaxReach = 40;
    private const int SectionCount = 12;
    private const int ShapeCount = 60;
    private const int WireCount = 40;
    private const double MinSectionSide = 100;
    private const double MaxSectionSide = 900;
    private const double MinShapeSide = 20;
    private const double MaxShapeSide = 200;

    [Fact]
    public void NodeAtReturnsTheTopmostShapeAndSkipsSections()
    {
        var tester = Tester(Document([Rect("low", 0, 0, 100, 100), Rect("high", 50, 50, 100, 100), Section("sec", -500, -500, 2000, 2000)]));

        Assert.Equal("high", tester.NodeAt(new GeoPoint(75, 75), 0)?.Id);
        Assert.Equal("low", tester.NodeAt(new GeoPoint(10, 10), 0)?.Id);
        Assert.Null(tester.NodeAt(new GeoPoint(-200, -200), 0));
    }

    [Fact]
    public void NodeAtHonoursPaddingAndExclusion()
    {
        var tester = Tester(Document([Rect("low", 0, 0, 100, 100), Rect("high", 50, 50, 100, 100)]));

        Assert.Equal("high", tester.NodeAt(new GeoPoint(160, 100), 14)?.Id);
        Assert.Null(tester.NodeAt(new GeoPoint(160, 100), 5));
        Assert.Equal("low", tester.NodeAt(new GeoPoint(75, 75), 0, "high")?.Id);
    }

    [Fact]
    public void NodeAtSkipsThePartOfAShapeItsSectionClipsAway()
    {
        var shape = Rect("shape", 350, 100, 100, 50).WithParent("sec");
        var tester = Tester(Document([Rect("below", 380, 90, 100, 100), Section("sec", 0, 0, 400, 300), shape]));

        Assert.Equal("shape", tester.NodeAt(new GeoPoint(390, 125), 0)?.Id);
        Assert.Equal("shape", tester.NodeAt(new GeoPoint(400, 125), 0)?.Id);
        Assert.Equal("below", tester.NodeAt(new GeoPoint(420, 125), 0)?.Id);
        Assert.Null(tester.NodeAt(new GeoPoint(420, 95), 10, "below"));
    }

    [Fact]
    public void NodeAtFollowsTheRoundedCornerOfTheSection()
    {
        var shape = Rect("shape", 380, 280, 50, 50).WithParent("sec");
        var tester = Tester(Document([Section("sec", 0, 0, 400, 300), shape]));

        Assert.Equal("shape", tester.NodeAt(new GeoPoint(392, 292), 0)?.Id);
        Assert.Null(tester.NodeAt(new GeoPoint(398, 298), 0));
    }

    [Fact]
    public void NodeAtClipsNestedShapesToTheIntersectionOfTheirSections()
    {
        var inner = Section("inner", 300, 50, 200, 200).WithParent("outer");
        var inside = Rect("inside", 350, 100, 40, 40).WithParent("inner");
        var outside = Rect("outside", 420, 100, 50, 50).WithParent("inner");
        var tester = Tester(Document([Section("outer", 0, 0, 400, 300), inner, inside, outside]));

        Assert.Equal("inside", tester.NodeAt(new GeoPoint(370, 120), 0)?.Id);
        Assert.Null(tester.NodeAt(new GeoPoint(440, 125), 0));
        Assert.Null(tester.NodeAt(new GeoPoint(440, 125), 30));
    }

    [Fact]
    public void SectionAtPrefersTheInnermostSection()
    {
        var inner = Section("inner", 100, 100, 200, 200).WithParent("outer");
        var tester = Tester(Document([inner, Section("outer", 0, 0, 600, 600)]));

        Assert.Equal("inner", tester.SectionAt(new GeoPoint(150, 150))?.Id);
        Assert.Equal("outer", tester.SectionAt(new GeoPoint(500, 500))?.Id);
        Assert.Null(tester.SectionAt(new GeoPoint(700, 700)));
    }

    [Fact]
    public void WireAtUsesTheToleranceAndPrefersTheTopWire()
    {
        var document = Document([Rect("a", 0, 0, 100, 50), Rect("b", 300, 0, 100, 50)]);
        document.AddWire(Wire("w1", Attached("a"), Attached("b")));
        document.AddWire(Wire("w2", Attached("a"), Attached("b")));
        var tester = Tester(document);

        Assert.Equal("w2", tester.WireAt(new GeoPoint(200, 30), 7)?.Id);
        Assert.Null(tester.WireAt(new GeoPoint(200, 40), 7));
    }

    [Fact]
    public void MarqueeTakesOverlappingShapesButOnlyEnclosedSections()
    {
        var tester = Tester(Document([Rect("partly", 90, 90, 50, 50), Rect("outside", 300, 300, 10, 10), Section("cut", 50, 50, 200, 200), Section("whole", 10, 10, 30, 30)]));

        var hits = tester.NodesInMarquee(new GeoRect(0, 0, 100, 100)).Select(node => node.Id);

        Assert.Equal(["partly", "whole"], hits);
    }

    [Fact]
    public void MarqueeIgnoresShapesThatOnlyTouchTheEdge()
    {
        var tester = Tester(Document([Rect("touching", 100, 0, 50, 50)]));

        Assert.Empty(tester.NodesInMarquee(new GeoRect(0, 0, 100, 100)));
    }

    [Fact]
    public void CornerHandlesKeepTheirScreenSizeAtAnyZoom()
    {
        var handles = HitTester.CornerHandles(Rect("n", 0, 0, 100, 50), 2);

        Assert.Equal([GeoCorner.NorthWest, GeoCorner.NorthEast, GeoCorner.SouthEast, GeoCorner.SouthWest], handles.Select(handle => handle.Corner));
        AssertRect(-3.5, -3.5, 4, 4, handles[0].Bounds);
        AssertRect(99.5, -3.5, 4, 4, handles[1].Bounds);
        AssertRect(99.5, 49.5, 4, 4, handles[2].Bounds);
        AssertRect(-3.5, 49.5, 4, 4, handles[3].Bounds);
    }

    [Fact]
    public void CornerHandleAtFindsTheHandleUnderThePointer()
    {
        var node = Rect("n", 0, 0, 100, 50);

        Assert.Equal(GeoCorner.SouthEast, HitTester.CornerHandleAt(node, new GeoPoint(103, 53), 1));
        Assert.Null(HitTester.CornerHandleAt(node, new GeoPoint(50, 25), 1));
    }

    [Theory]
    [InlineData(102, 15, GeoSides.East)]
    [InlineData(97, 15, GeoSides.East)]
    [InlineData(-4, 30, GeoSides.West)]
    [InlineData(60, 3, GeoSides.North)]
    [InlineData(60, 54, GeoSides.South)]
    [InlineData(3, 2, GeoSides.West | GeoSides.North)]
    public void SideHandleAtFindsTheBandStraddlingEachSide(double x, double y, GeoSides expected)
    {
        Assert.Equal(expected, HitTester.SideHandleAt(Rect("n", 0, 0, 100, 50), new GeoPoint(x, y), 1));
    }

    [Theory]
    [InlineData(50, 25)]
    [InlineData(106, 25)]
    [InlineData(60, -6)]
    [InlineData(-6, -6)]
    public void SideHandleAtMissesAwayFromTheSides(double x, double y)
    {
        Assert.Null(HitTester.SideHandleAt(Rect("n", 0, 0, 100, 50), new GeoPoint(x, y), 1));
    }

    [Fact]
    public void SideHandleBandKeepsItsScreenWidthAtAnyZoom()
    {
        var node = Rect("n", 0, 0, 100, 50);

        Assert.Equal(GeoSides.East, HitTester.SideHandleAt(node, new GeoPoint(102, 15), 2));
        Assert.Null(HitTester.SideHandleAt(node, new GeoPoint(104, 15), 2));
        Assert.Equal(GeoSides.East, HitTester.SideHandleAt(node, new GeoPoint(108, 15), 0.5));
    }

    [Fact]
    public void SideHandleAtPicksTheNearerSideWhereTheBandsOfAThinNodeOverlap()
    {
        var node = Rect("n", 0, 0, 100, 6);

        Assert.Equal(GeoSides.North, HitTester.SideHandleAt(node, new GeoPoint(50, 2), 1));
        Assert.Equal(GeoSides.South, HitTester.SideHandleAt(node, new GeoPoint(50, 4), 1));
    }

    [Fact]
    public void PortAtScalesTheGrabDistanceWithZoom()
    {
        var node = Rect("n", 0, 0, 100, 50);

        Assert.Equal(DiagramPortSide.East, HitTester.PortAt(node, new GeoPoint(110, 25), 1));
        Assert.Null(HitTester.PortAt(node, new GeoPoint(110, 25), 2));
    }

    [Fact]
    public void WireEndAtFindsTheDraggableEnds()
    {
        var document = Document([Rect("a", 0, 0, 100, 50)]);
        var wire = Wire("w", Attached("a"), Loose(300, 25));
        document.AddWire(wire);
        var tester = Tester(document);

        Assert.Equal(DiagramWireEndRole.From, tester.WireEndAt(wire, new GeoPoint(103, 25), 1));
        Assert.Equal(DiagramWireEndRole.To, tester.WireEndAt(wire, new GeoPoint(300, 28), 1));
        Assert.Null(tester.WireEndAt(wire, new GeoPoint(200, 25), 1));
    }

    [Fact]
    public void IndexedHitTestsMatchAScanOfTheDocument()
    {
        var random = new Random(Seed);
        var document = NestedDocument(random);
        var tester = Tester(document);
        var sections = new SectionHierarchy(document);
        var routes = document.Wires.Select(wire => (Wire: wire, Geometry: WireRouter.Build(document, wire))).ToArray();

        for (var i = 0; i < ProbeCount; i++)
        {
            var point = new GeoPoint(random.NextDouble() * ProbeSpan, random.NextDouble() * ProbeSpan);
            var reach = random.NextDouble() * MaxReach;
            var excluded = random.Next(2) == 0 ? null : document.Nodes[random.Next(document.Nodes.Count)].Id;

            Assert.Equal(ScanNodeAt(document, point, reach, excluded)?.Id, tester.NodeAt(point, reach, excluded)?.Id);
            Assert.Equal(ScanSectionAt(document, sections, point)?.Id, tester.SectionAt(point)?.Id);
            Assert.Equal(ScanWireAt(routes, point, reach)?.Id, tester.WireAt(point, reach)?.Id);
        }
    }

    [Fact]
    public void NodeAtCountsPointsExactlyOnTheEdge()
    {
        var tester = Tester(Document([Rect("n", 100, 100, 50, 50)]));

        Assert.Equal("n", tester.NodeAt(new GeoPoint(150, 150), 0)?.Id);
        Assert.Equal("n", tester.NodeAt(new GeoPoint(160, 100), 10)?.Id);
        Assert.Null(tester.NodeAt(new GeoPoint(160.001, 100), 10));
    }

    private static HitTester Tester(DiagramDocument document) => new(document, new SectionHierarchy(document), new SpatialIndex(document));

    // Overlapping sections nest shapes that stick out of them, so the clip decides many probes.
    private static DiagramDocument NestedDocument(Random random)
    {
        var nodes = new List<DiagramNode>();
        for (var i = 0; i < SectionCount; i++)
        {
            var parentId = i == 0 ? null : $"s{random.Next(i)}";
            nodes.Add(Section($"s{i}", random.NextDouble() * ProbeSpan, random.NextDouble() * ProbeSpan, MinSectionSide + (random.NextDouble() * MaxSectionSide), MinSectionSide + (random.NextDouble() * MaxSectionSide)) with { ParentId = parentId });
        }

        for (var i = 0; i < ShapeCount; i++)
        {
            var parentId = random.Next(3) == 0 ? null : $"s{random.Next(SectionCount)}";
            nodes.Add(Rect($"n{i}", random.NextDouble() * ProbeSpan, random.NextDouble() * ProbeSpan, MinShapeSide + (random.NextDouble() * MaxShapeSide), MinShapeSide + (random.NextDouble() * MaxShapeSide)) with { ParentId = parentId });
        }

        var document = Document(nodes.OrderBy(_ => random.Next()));
        for (var i = 0; i < WireCount; i++)
        {
            var routing = (DiagramRouting)random.Next(Enum.GetValues<DiagramRouting>().Length);
            document.AddWire(Wire($"w{i}", Attached($"n{random.Next(ShapeCount)}"), Attached($"n{random.Next(ShapeCount)}")) with { Routing = routing });
        }

        return document;
    }

    private static DiagramNode? ScanNodeAt(DiagramDocument document, GeoPoint point, double padding, string? excludedId) =>
        document.Nodes.LastOrDefault(node => !node.IsSection && node.Id != excludedId && node.Bounds.Inflate(padding).Contains(point) && SectionClipPath.Of(document, node).Contains(point));

    private static DiagramNode? ScanSectionAt(DiagramDocument document, SectionHierarchy sections, GeoPoint point) => document.Nodes
        .Select((node, index) => (Node: node, Index: index))
        .Where(entry => entry.Node.IsSection && entry.Node.Bounds.Contains(point))
        .OrderBy(entry => sections.DepthOf(entry.Node))
        .ThenBy(entry => entry.Index)
        .LastOrDefault().Node;

    private static DiagramWire? ScanWireAt((DiagramWire Wire, WireGeometry Geometry)[] routes, GeoPoint point, double tolerance) =>
        routes.LastOrDefault(route => route.Geometry.DistanceTo(point) <= tolerance).Wire;
}
