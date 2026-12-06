using CGrapher.Core.Geometry;
using CGrapher.Core.Model;
using static CGrapher.Core.Tests.TestDiagrams;

namespace CGrapher.Core.Tests;

public sealed class GeometryShapeTests
{
    [Theory]
    [InlineData(DiagramNodeKind.Rectangle)]
    [InlineData(DiagramNodeKind.Text)]
    [InlineData(DiagramNodeKind.Section)]
    public void BoxKindsUseAPlainRectangle(DiagramNodeKind kind)
    {
        Assert.Equal("M0 0L160 0L160 80L0 80Z", ShapeOutline.Build(kind, 160, 80).ToSvgData());
    }

    [Fact]
    public void RoundedRectangleUsesFourteenUnitCorners()
    {
        Assert.Equal(
            "M14 0L146 0A14 14 0 0 1 160 14L160 66A14 14 0 0 1 146 80L14 80A14 14 0 0 1 0 66L0 14A14 14 0 0 1 14 0Z",
            ShapeOutline.Build(DiagramNodeKind.RoundedRectangle, 160, 80).ToSvgData());
    }

    [Fact]
    public void RoundedCornersShrinkToHalfTheShortSide()
    {
        Assert.Equal(
            "M5 0L15 0A5 5 0 0 1 20 5L20 5A5 5 0 0 1 15 10L5 10A5 5 0 0 1 0 5L0 5A5 5 0 0 1 5 0Z",
            ShapeOutline.Build(DiagramNodeKind.RoundedRectangle, 20, 10).ToSvgData());
    }

    [Fact]
    public void EllipseIsTwoLargeClockwiseArcs()
    {
        Assert.Equal("M0 45A75 45 0 1 1 150 45A75 45 0 1 1 0 45Z", ShapeOutline.Build(DiagramNodeKind.Ellipse, 150, 90).ToSvgData());
    }

    [Fact]
    public void DiamondTouchesEdgeMidpoints()
    {
        Assert.Equal("M80 0L160 55L80 110L0 55Z", ShapeOutline.Build(DiagramNodeKind.Diamond, 160, 110).ToSvgData());
    }

    [Fact]
    public void HexagonInsetIsTwentyTwoPercentCappedByHalfHeight()
    {
        var wide = ShapeOutline.Build(DiagramNodeKind.Hexagon, 160, 90).Commands;
        AssertPoint(35.2, 0, Assert.IsType<GeoMoveTo>(wide[0]).To);
        AssertPoint(124.8, 0, Assert.IsType<GeoLineTo>(wide[1]).To);

        var flat = ShapeOutline.Build(DiagramNodeKind.Hexagon, 400, 40).Commands;
        AssertPoint(20, 0, Assert.IsType<GeoMoveTo>(flat[0]).To);
    }

    [Fact]
    public void ParallelogramSkewIsCappedAtTwentySix()
    {
        Assert.Equal("M26 0L170 0L144 80L0 80Z", ShapeOutline.Build(DiagramNodeKind.Parallelogram, 170, 80).ToSvgData());
        Assert.Equal("M22 0L100 0L78 80L0 80Z", ShapeOutline.Build(DiagramNodeKind.Parallelogram, 100, 80).ToSvgData());
    }

    [Fact]
    public void CylinderHasCapsAndAFrontRim()
    {
        Assert.Equal("M0 12A60 12 0 0 1 120 12L120 98A60 12 0 0 1 0 98Z", ShapeOutline.Build(DiagramNodeKind.Cylinder, 120, 110).ToSvgData());
        Assert.Equal("M0 12A60 12 0 0 0 120 12", ShapeOutline.CylinderRim(120, 110).ToSvgData());
    }

    [Fact]
    public void ShortCylinderCapIsFourteenPercentOfHeight()
    {
        var arc = Assert.IsType<GeoArcTo>(ShapeOutline.Build(DiagramNodeKind.Cylinder, 120, 50).Commands[1]);

        Assert.Equal(7, arc.RadiusY, 9);
    }

    [Theory]
    [InlineData(DiagramNodeKind.Rectangle, 160, 80, 8, 4, 144, 72)]
    [InlineData(DiagramNodeKind.Text, 160, 40, 8, 4, 144, 32)]
    [InlineData(DiagramNodeKind.Diamond, 160, 110, 32, 19.8, 96, 70.4)]
    [InlineData(DiagramNodeKind.Ellipse, 150, 90, 18, 9, 114, 72)]
    [InlineData(DiagramNodeKind.Cylinder, 120, 110, 8, 16, 104, 90)]
    [InlineData(DiagramNodeKind.Hexagon, 160, 90, 24.64, 4, 110.72, 82)]
    [InlineData(DiagramNodeKind.Parallelogram, 170, 80, 20.8, 4, 128.4, 72)]
    [InlineData(DiagramNodeKind.Rectangle, 10, 6, 8, 4, 1, 1)]
    public void LabelBoxFollowsTheOutlineInsets(DiagramNodeKind kind, double w, double h, double x, double y, double bw, double bh)
    {
        AssertRect(x, y, bw, bh, ShapeLayout.LabelBox(Node("n", kind, 0, 0, w, h)));
    }

    [Fact]
    public void IconImagePutsTheLabelBelowTheIcon()
    {
        var node = Rect("n", 0, 0, 160, 80).WithImage("i1", DiagramImageMode.Icon);

        AssertRect(58, 8, 44, 44, ShapeLayout.IconBox(160, 80));
        AssertRect(6, 54, 148, 22, ShapeLayout.LabelBox(node));
    }

    [Fact]
    public void FillImageTurnsTheLabelIntoACaptionBelowTheNode()
    {
        var node = Rect("n", 0, 0, 160, 80).WithImage("i1", DiagramImageMode.Fill);

        AssertRect(-20, 84, 200, 40, ShapeLayout.LabelBox(node));
    }

    [Fact]
    public void IconNeverShrinksBelowSixteen()
    {
        AssertRect(-3, 8, 16, 16, ShapeLayout.IconBox(10, 10));
    }

    [Fact]
    public void PortsSitOnEdgeMidpoints()
    {
        var node = Rect("n", 100, 50, 160, 80);

        AssertPoint(180, 50, ShapePorts.Position(node, DiagramPortSide.North));
        AssertPoint(260, 90, ShapePorts.Position(node, DiagramPortSide.East));
        AssertPoint(180, 130, ShapePorts.Position(node, DiagramPortSide.South));
        AssertPoint(100, 90, ShapePorts.Position(node, DiagramPortSide.West));
    }

    [Fact]
    public void ParallelogramSidePortsMoveOntoTheSlantedEdges()
    {
        var node = Node("n", DiagramNodeKind.Parallelogram, 0, 0, 170, 80);

        AssertPoint(157, 40, ShapePorts.Position(node, DiagramPortSide.East));
        AssertPoint(13, 40, ShapePorts.Position(node, DiagramPortSide.West));
        AssertPoint(85, 0, ShapePorts.Position(node, DiagramPortSide.North));
        AssertPoint(85, 80, ShapePorts.Position(node, DiagramPortSide.South));
    }

    [Theory]
    [InlineData(200, 25, DiagramPortSide.East)]
    [InlineData(-200, 25, DiagramPortSide.West)]
    [InlineData(50, -100, DiagramPortSide.North)]
    [InlineData(50, 26, DiagramPortSide.South)]
    [InlineData(50, 25, DiagramPortSide.East)]
    [InlineData(150, 75, DiagramPortSide.East)]
    public void FacingSideComparesOffsetsRelativeToSize(double x, double y, DiagramPortSide expected)
    {
        Assert.Equal(expected, ShapePorts.FacingSide(new GeoRect(0, 0, 100, 50), new GeoPoint(x, y)));
    }

    [Theory]
    [InlineData(0, 0, 100, 10, DiagramPortSide.West)]
    [InlineData(100, 10, 0, 0, DiagramPortSide.East)]
    [InlineData(0, 0, 10, 100, DiagramPortSide.North)]
    [InlineData(0, 100, 0, 0, DiagramPortSide.South)]
    public void FreeSidePointsBackTowardTheOtherEnd(double fromX, double fromY, double x, double y, DiagramPortSide expected)
    {
        Assert.Equal(expected, ShapePorts.FreeSide(new GeoPoint(fromX, fromY), new GeoPoint(x, y)));
    }

    [Fact]
    public void NearestPortRespectsTheDistanceLimit()
    {
        var node = Rect("n", 0, 0, 100, 50);

        Assert.Equal(DiagramPortSide.East, ShapePorts.NearestPort(node, new GeoPoint(100, 26), 11));
        Assert.Equal(DiagramPortSide.South, ShapePorts.NearestPort(node, new GeoPoint(50, 60), 11));
        Assert.Null(ShapePorts.NearestPort(node, new GeoPoint(50, 25), 11));
        Assert.Null(ShapePorts.NearestPort(node, new GeoPoint(100, 36), 11));
    }
}
