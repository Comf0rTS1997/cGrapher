using CGrapher.Core.Geometry;
using CGrapher.Core.Interaction;
using CGrapher.Core.Model;
using static CGrapher.Core.Tests.TestDiagrams;

namespace CGrapher.Core.Tests.Interaction;

public sealed class CanvasSideResizeTests
{
    [Theory]
    [InlineData(162, 15, GeoSides.East)]
    [InlineData(157, 65, GeoSides.East)]
    [InlineData(-3, 15, GeoSides.West)]
    [InlineData(130, -2, GeoSides.North)]
    [InlineData(30, 83, GeoSides.South)]
    public void PressesOnTheBandAlongASideOfTheLoneSelectedNodeHitThatSide(double x, double y, GeoSides side)
    {
        var rig = new CanvasTestRig();
        rig.Editor.Select(rig.AddRect(0, 0, 160, 80));

        var hit = Resolve(rig, x, y);

        Assert.Equal(CanvasHitKind.SideHandle, hit.Kind);
        Assert.Equal(side, hit.Sides);
    }

    [Fact]
    public void CornerHandlesPortsAndTheBodyKeepTheirHitsOnTheSelectedNode()
    {
        var rig = new CanvasTestRig();
        var id = rig.AddRect(0, 0, 160, 80);
        rig.Editor.Select(id);

        var corner = Resolve(rig, 163, 83);
        var port = Resolve(rig, 162, 40);
        var body = Resolve(rig, 80, 40);

        Assert.Equal(CanvasHit.OfCorner(id, GeoCorner.SouthEast), corner);
        Assert.Equal(GeoSides.East | GeoSides.South, corner.Sides);
        Assert.Equal(CanvasHit.OfPort(id, DiagramPortSide.East), port);
        Assert.Equal(CanvasHit.Of(CanvasHitKind.Node, id), body);
    }

    [Fact]
    public void OnlyTheLoneSelectedNodeHasSideBands()
    {
        var rig = new CanvasTestRig();
        var a = rig.AddRect(0, 0, 160, 80);
        var b = rig.AddRect(400, 0, 100, 50);

        var unselected = Resolve(rig, 162, 15);
        rig.Editor.Select([a, b]);
        var multiple = Resolve(rig, 162, 15);
        rig.Drag(162, 15, 300, 15);

        Assert.Equal(CanvasHitKind.Canvas, unselected.Kind);
        Assert.Equal(CanvasHitKind.Canvas, multiple.Kind);
        AssertRect(0, 0, 160, 80, rig.Node(a).Bounds);
    }

    [Theory]
    [InlineData(162, 15, CanvasCursor.ResizeWestEast)]
    [InlineData(-3, 65, CanvasCursor.ResizeWestEast)]
    [InlineData(130, -2, CanvasCursor.ResizeNorthSouth)]
    [InlineData(30, 83, CanvasCursor.ResizeNorthSouth)]
    [InlineData(163, 83, CanvasCursor.ResizeNorthwestSoutheast)]
    [InlineData(3, 77, CanvasCursor.ResizeNortheastSouthwest)]
    [InlineData(162, 40, CanvasCursor.Crosshair)]
    [InlineData(80, 40, CanvasCursor.Move)]
    public void HoverOverTheSelectedNodeShowsTheCursorOfWhatAPressWouldGrab(double x, double y, CanvasCursor expected)
    {
        var rig = new CanvasTestRig();
        rig.Editor.Select(rig.AddRect(0, 0, 160, 80));

        rig.Move(x, y);

        Assert.Equal(expected, rig.Canvas.Cursor);
    }

    [Fact]
    public void DraggingASideResizesOnlyThatDimensionAsOneUndoStep()
    {
        var rig = new CanvasTestRig();
        var id = rig.AddRect(0, 0, 160, 80);
        rig.Editor.Select(id);

        rig.Press(162, 15);
        rig.Move(200, 30);
        var gesture = rig.Canvas.Gesture;
        var cursor = rig.Canvas.Cursor;
        rig.Move(233, 50);
        rig.Release(233, 50);
        var resized = rig.Node(id).Bounds;
        rig.Editor.Undo();

        Assert.Equal(CanvasGestureKind.Resize, gesture);
        Assert.Equal(CanvasCursor.ResizeWestEast, cursor);
        AssertRect(0, 0, 230, 80, resized);
        AssertRect(0, 0, 160, 80, rig.Node(id).Bounds);
    }

    [Fact]
    public void AltDragOfASideSkipsSnapping()
    {
        var rig = new CanvasTestRig();
        var id = rig.AddRect(0, 0, 160, 80);
        rig.Editor.Select(id);

        rig.Press(-2, 60);
        rig.Move(-29, 60, CanvasModifiers.Alt);
        rig.Release(-29, 60, CanvasModifiers.Alt);

        AssertRect(-27, 0, 187, 80, rig.Node(id).Bounds);
    }

    [Fact]
    public void ShiftDragOfASideKeepsTheAspectRatioAboutTheCentre()
    {
        var rig = new CanvasTestRig();
        var id = rig.AddRect(0, 0, 160, 80);
        rig.Editor.Select(id);

        rig.Press(130, -2);
        rig.Move(130, -42, CanvasModifiers.Shift);
        rig.Release(130, -42, CanvasModifiers.Shift);

        AssertRect(-40, -40, 240, 120, rig.Node(id).Bounds);
    }

    [Fact]
    public void EscapeCancelsASideResizeAndRestoresTheBounds()
    {
        var rig = new CanvasTestRig();
        var id = rig.AddRect(0, 0, 160, 80);
        rig.Editor.Select(id);

        rig.Press(162, 15);
        rig.Move(300, 15);
        rig.Key(CanvasKey.Escape);
        rig.Release(300, 15);

        AssertRect(0, 0, 160, 80, rig.Node(id).Bounds);
        Assert.Equal(CanvasGestureKind.None, rig.Canvas.Gesture);
    }

    [Fact]
    public void DraggingASideOfTheSelectedSectionAdoptsAndReleasesShapes()
    {
        var rig = new CanvasTestRig();
        var section = rig.AddSection(0, 0, 400, 300);
        var shape = rig.AddRect(500, 100, 60, 40);
        rig.Editor.Select(section);

        rig.Drag(402, 200, 602, 200);
        var adoptedBy = rig.Node(shape).ParentId;
        rig.Drag(602, 200, 352, 200);

        Assert.Equal(section, adoptedBy);
        AssertRect(0, 0, 350, 300, rig.Node(section).Bounds);
        Assert.Null(rig.Node(shape).ParentId);
    }

    // At 100 % with no pan the rig's screen and world points coincide.
    private static CanvasHit Resolve(CanvasTestRig rig, double x, double y)
    {
        var point = new GeoPoint(x, y);
        return new CanvasHitResolver(rig.Editor, rig.Camera, new CanvasTestLabels()).ResolveSelect(point, point);
    }
}
