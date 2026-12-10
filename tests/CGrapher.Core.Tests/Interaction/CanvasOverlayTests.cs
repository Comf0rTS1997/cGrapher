using CGrapher.Core.Geometry;
using CGrapher.Core.Interaction;
using CGrapher.Core.Model;
using CGrapher.Core.Settings;
using static CGrapher.Core.Tests.TestDiagrams;

namespace CGrapher.Core.Tests.Interaction;

public sealed class CanvasOverlayTests
{
    private const int Precision = 9;

    [Fact]
    public void HoveringAWireUnderTheSelectToolMarksItForTheHoverHalo()
    {
        var rig = new CanvasTestRig();
        var a = rig.AddRect(0, 0, 100, 50);
        var b = rig.AddRect(300, 0, 100, 50);
        var wire = rig.AddWire(a, DiagramPortSide.East, b, DiagramPortSide.West);

        rig.Move(200, 27);
        Assert.Equal(wire, rig.Canvas.GetOverlay().HoverWireId);
        Assert.Equal(CanvasCursor.Hand, rig.Canvas.Cursor);
        rig.Move(50, 25);
        Assert.Null(rig.Canvas.GetOverlay().HoverWireId);
        rig.Move(200, 300);

        Assert.Null(rig.Canvas.GetOverlay().HoverWireId);
    }

    [Fact]
    public void OtherToolsHeldSpaceAndRunningGesturesShowNoWireHover()
    {
        var rig = new CanvasTestRig();
        var a = rig.AddRect(0, 0, 100, 50);
        var b = rig.AddRect(300, 0, 100, 50);
        rig.AddWire(a, DiagramPortSide.East, b, DiagramPortSide.West);
        rig.Move(200, 25);

        rig.View.ActiveTool = EditorTool.Pan;
        Assert.Null(rig.Canvas.GetOverlay().HoverWireId);
        rig.View.ActiveTool = EditorTool.Select;
        Assert.NotNull(rig.Canvas.GetOverlay().HoverWireId);
        rig.Key(CanvasKey.Space);
        Assert.Null(rig.Canvas.GetOverlay().HoverWireId);
        rig.Canvas.KeyUp(CanvasKey.Space);
        rig.Press(500, 500);
        rig.Move(200, 25);

        Assert.Null(rig.Canvas.GetOverlay().HoverWireId);
    }

    [Fact]
    public void ASingleSelectedNodeShowsItsOutlineAndCornerHandles()
    {
        var rig = new CanvasTestRig();
        rig.Editor.Select(rig.AddRect(0, 0, 100, 50));

        var overlay = rig.Canvas.GetOverlay();

        var outline = Assert.Single(overlay.SelectionOutlines);
        AssertRect(-3, -3, 106, 56, outline.Bounds);
        Assert.Equal(CanvasOverlayMetrics.SelectionCornerRadius, outline.CornerRadius);
        Assert.Null(overlay.SelectionBox);
        Assert.Equal([GeoCorner.NorthWest, GeoCorner.NorthEast, GeoCorner.SouthEast, GeoCorner.SouthWest], overlay.CornerHandles.Select(handle => handle.Corner));
        AssertRect(99, 49, 8, 8, overlay.CornerHandles[2].Bounds);
        Assert.Empty(overlay.WireEndHandles);
    }

    [Fact]
    public void AMultiSelectionShowsTheDashedBoxWithoutHandles()
    {
        var rig = new CanvasTestRig();
        rig.Editor.Select([rig.AddRect(0, 0, 100, 50), rig.AddRect(200, 100, 100, 50)]);

        var overlay = rig.Canvas.GetOverlay();

        Assert.Equal(2, overlay.SelectionOutlines.Count);
        AssertRect(-10, -10, 320, 170, overlay.SelectionBox!.Value.Bounds);
        Assert.Empty(overlay.CornerHandles);
    }

    [Fact]
    public void OnlyNodesNearTheViewGetOutlinesWhileTheBoxSpansTheWholeSelection()
    {
        var rig = new CanvasTestRig();
        rig.Editor.Select([rig.AddRect(0, 0, 100, 50), rig.AddRect(5000, 5000, 100, 50)]);

        var overlay = rig.Canvas.GetOverlay();

        AssertRect(-3, -3, 106, 56, Assert.Single(overlay.SelectionOutlines).Bounds);
        AssertRect(-10, -10, 5120, 5070, overlay.SelectionBox!.Value.Bounds);
    }

    [Fact]
    public void OverlaySizesStayConstantOnScreen()
    {
        var rig = new CanvasTestRig();
        rig.Editor.Select(rig.AddRect(0, 0, 100, 50));
        rig.Camera.Set(2, default);

        var overlay = rig.Canvas.GetOverlay();

        Assert.Equal(2, overlay.Zoom);
        AssertRect(-1.5, -1.5, 103, 53, overlay.SelectionOutlines[0].Bounds);
        Assert.Equal(4, overlay.CornerHandles[0].Bounds.Width, Precision);
        Assert.Equal(1, overlay.CornerHandles[0].CornerRadius, Precision);
    }

    [Fact]
    public void ASelectedWireShowsEndHandlesOnlyUnderTheSelectAndWireTools()
    {
        var rig = new CanvasTestRig();
        var a = rig.AddRect(0, 0, 100, 50);
        var b = rig.AddRect(300, 0, 100, 50);
        rig.Editor.Select(rig.AddWire(a, DiagramPortSide.East, b, DiagramPortSide.West));

        var ends = rig.Canvas.GetOverlay().WireEndHandles;
        rig.View.ActiveTool = EditorTool.Wire;
        var wireToolEnds = rig.Canvas.GetOverlay().WireEndHandles;
        rig.View.ActiveTool = EditorTool.Pan;

        Assert.Equal(new CanvasOverlayWireEnd(DiagramWireEndRole.From, new GeoPoint(100, 25), 5), ends[0]);
        Assert.Equal(new CanvasOverlayWireEnd(DiagramWireEndRole.To, new GeoPoint(300, 25), 5), ends[1]);
        Assert.Equal(ends, wireToolEnds);
        Assert.Empty(rig.Canvas.GetOverlay().WireEndHandles);
    }

    [Fact]
    public void TheWireToolShowsNoCornerHandles()
    {
        var rig = new CanvasTestRig();
        rig.Editor.Select(rig.AddRect(0, 0, 100, 50));
        rig.View.ActiveTool = EditorTool.Wire;

        Assert.Empty(rig.Canvas.GetOverlay().CornerHandles);
    }

    [Fact]
    public void DraggingHidesTheHandlesAndTheHoverPorts()
    {
        var rig = new CanvasTestRig();
        var id = rig.AddRect(0, 0, 100, 50);
        rig.Editor.Select(id);

        rig.Move(50, 25);
        var idle = rig.Canvas.GetOverlay();
        rig.Press(50, 25);
        rig.Move(80, 25);
        var overlay = rig.Canvas.GetOverlay();

        Assert.Equal(4, idle.Ports.Count);
        Assert.Equal(4, idle.CornerHandles.Count);

        Assert.Empty(overlay.CornerHandles);
        Assert.Empty(overlay.Ports);
        Assert.Single(overlay.SelectionOutlines);
    }

    [Fact]
    public void HoveringANodeShowsItsPortsWithTheHotOne()
    {
        var rig = new CanvasTestRig();
        rig.AddRect(0, 0, 100, 50);

        rig.Move(50, 63);
        var near = rig.Canvas.GetOverlay().Ports;
        rig.Move(100, 26);
        var onPort = rig.Canvas.GetOverlay().Ports;
        rig.Canvas.PointerExited();

        Assert.Equal(4, near.Count);
        Assert.DoesNotContain(near, port => port.IsHot);
        var hot = Assert.Single(onPort, port => port.IsHot);
        Assert.Equal(DiagramPortSide.East, hot.Side);
        Assert.Equal(CanvasOverlayMetrics.HotPortRadius, hot.Radius);
        Assert.Empty(rig.Canvas.GetOverlay().Ports);
    }

    [Fact]
    public void HoverPortsAreHiddenForOtherToolsWhileSpaceIsHeldAndWhileEditing()
    {
        var rig = new CanvasTestRig();
        rig.AddRect(0, 0, 100, 50);
        rig.Move(50, 25);

        rig.Key(CanvasKey.Space);
        Assert.Empty(rig.Canvas.GetOverlay().Ports);
        rig.Canvas.KeyUp(CanvasKey.Space);
        Assert.Equal(4, rig.Canvas.GetOverlay().Ports.Count);
        rig.View.ActiveTool = EditorTool.Rectangle;
        Assert.Empty(rig.Canvas.GetOverlay().Ports);
        rig.View.ActiveTool = EditorTool.Select;
        rig.DoubleClick(50, 25);

        Assert.Empty(rig.Canvas.GetOverlay().Ports);
    }

    [Fact]
    public void TheIdleCursorFollowsWhatIsUnderThePointer()
    {
        var rig = new CanvasTestRig();
        var a = rig.AddRect(0, 0, 100, 50);
        var b = rig.AddRect(300, 0, 100, 50);
        rig.AddWire(a, DiagramPortSide.East, b, DiagramPortSide.West);
        rig.Editor.Select(a);

        Assert.Equal(CanvasCursor.Default, CursorAt(rig, 600, 600));
        Assert.Equal(CanvasCursor.Move, CursorAt(rig, 50, 25));
        Assert.Equal(CanvasCursor.Crosshair, CursorAt(rig, 100, 25));
        Assert.Equal(CanvasCursor.Hand, CursorAt(rig, 200, 25));
        Assert.Equal(CanvasCursor.ResizeNorthwestSoutheast, CursorAt(rig, 103, 53));
        Assert.Equal(CanvasCursor.ResizeNortheastSouthwest, CursorAt(rig, 103, -3));
    }

    [Fact]
    public void CursorFollowsToolsSpaceAndPanning()
    {
        var rig = new CanvasTestRig();
        var changes = 0;
        rig.Canvas.CursorChanged += (_, _) => changes++;
        rig.Move(600, 600);

        rig.View.ActiveTool = EditorTool.Hexagon;
        Assert.Equal(CanvasCursor.Crosshair, rig.Canvas.Cursor);
        rig.View.ActiveTool = EditorTool.Pan;
        Assert.Equal(CanvasCursor.Grab, rig.Canvas.Cursor);
        rig.Press(600, 600);
        Assert.Equal(CanvasCursor.Grabbing, rig.Canvas.Cursor);
        rig.Release(600, 600);
        rig.View.ActiveTool = EditorTool.Select;
        Assert.Equal(CanvasCursor.Default, rig.Canvas.Cursor);
        rig.Key(CanvasKey.Space);
        Assert.Equal(CanvasCursor.Grab, rig.Canvas.Cursor);
        rig.Canvas.FocusLost();

        Assert.Equal(CanvasCursor.Default, rig.Canvas.Cursor);
        Assert.Equal(7, changes);
    }

    [Fact]
    public void RedrawIsRequestedForOverlayChangesButNotForIdleMovesOverEmptyCanvas()
    {
        var rig = new CanvasTestRig();
        rig.AddRect(0, 0, 100, 50);
        rig.Move(600, 600);
        var before = rig.RedrawCount;

        rig.Move(610, 600);
        Assert.Equal(before, rig.RedrawCount);
        rig.Move(50, 25);

        Assert.Equal(before + 1, rig.RedrawCount);
    }

    private static CanvasCursor CursorAt(CanvasTestRig rig, double x, double y)
    {
        rig.Move(x, y);
        return rig.Canvas.Cursor;
    }
}
