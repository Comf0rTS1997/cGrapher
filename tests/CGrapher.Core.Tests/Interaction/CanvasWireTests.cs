using CGrapher.Core.Geometry;
using CGrapher.Core.Interaction;
using CGrapher.Core.Model;
using CGrapher.Core.Settings;
using static CGrapher.Core.Tests.TestDiagrams;

namespace CGrapher.Core.Tests.Interaction;

public sealed class CanvasWireTests
{
    [Fact]
    public void DraggingFromAHoveredPortToANodeCreatesAWire()
    {
        var (rig, a, b) = TwoNodes();

        rig.Move(100, 25);
        rig.Press(100, 25);
        Assert.Equal(CanvasGestureKind.Connect, rig.Canvas.Gesture);
        rig.Move(300, 25);
        var overlay = rig.Canvas.GetOverlay();
        rig.Release(300, 25);

        Assert.NotNull(overlay.LinkPath);
        AssertRect(295, -5, 110, 60, overlay.LinkTarget!.Value.Bounds);
        Assert.Equal(DiagramPortSide.West, Assert.Single(overlay.Ports, port => port.IsHot).Side);
        var wire = Assert.Single(rig.Editor.Document.Wires);
        Assert.Equal(new DiagramWireEnd.Attached(a, DiagramPortSide.East), wire.From);
        Assert.Equal(new DiagramWireEnd.Attached(b, DiagramPortSide.West), wire.To);
        Assert.Equal([wire.Id], rig.Editor.SelectedIds);
        Assert.Equal(CanvasGestureKind.None, rig.Canvas.Gesture);
    }

    [Fact]
    public void WireToolConnectsFromAnywhereOnANodeAndOpensThePickerOnEmptyCanvas()
    {
        var (rig, a, b) = TwoNodes();
        rig.Key(CanvasKey.W);

        rig.Drag(50, 25, 350, 25);
        rig.Drag(350, 25, 603, 297);

        var wire = Assert.Single(rig.Editor.Document.Wires);
        Assert.Equal(new DiagramWireEnd.Attached(a, null), wire.From);
        Assert.Equal(new DiagramWireEnd.Attached(b, null), wire.To);
        AssertPoint(600, 300, Assert.Single(rig.PickerRequests).WorldPoint);
        Assert.Equal(EditorTool.Wire, rig.View.ActiveTool);
    }

    [Fact]
    public void ADropOnEmptyCanvasSnapsThePickerPointUnlessAltIsHeld()
    {
        var (rig, _, _) = TwoNodes();

        rig.Drag(100, 25, 203, 197);
        rig.Canvas.CompletePickerLooseEnd();
        rig.Editor.ClearSelection();
        rig.Drag(100, 25, 203, 197, CanvasModifiers.Alt);
        rig.Canvas.CompletePickerLooseEnd();

        Assert.Equal([new GeoPoint(200, 200), new GeoPoint(203, 197)], rig.PickerRequests.Select(request => request.WorldPoint));
        Assert.Equal([Loose(200, 200), Loose(203, 197)], rig.Editor.Document.Wires.Select(wire => wire.To));
    }

    [Fact]
    public void AQuickSecondPressOnTheSelectedWiresEndWithTheWireToolDragsItInsteadOfEditingTheLabel()
    {
        var rig = new CanvasTestRig();
        var wireId = rig.Editor.AddWire(Loose(500, 300), Loose(700, 300)).Id;
        rig.Key(CanvasKey.W);

        rig.Click(700, 300);
        rig.PressAfter(100, 700, 300);
        rig.Move(700, 400);
        rig.Release(700, 400);

        Assert.Empty(rig.LabelEdits);
        Assert.Equal(Loose(700, 400), rig.Editor.Document.GetWire(wireId).To);
    }

    [Fact]
    public void WireToolDrawsAFreeWireOnEmptyCanvasWithALivePreview()
    {
        var rig = new CanvasTestRig();
        rig.Key(CanvasKey.W);

        rig.Press(503, 297);
        var pressed = rig.Canvas.GetOverlay();
        Assert.Equal(CanvasGestureKind.FreeWire, rig.Canvas.Gesture);
        rig.Move(600, 350);
        var dragging = rig.Canvas.GetOverlay();
        rig.Release(707, 402);

        Assert.Null(pressed.LinkPath);
        Assert.NotNull(dragging.LinkPath);
        Assert.Null(dragging.LinkTarget);
        var wire = Assert.Single(rig.Editor.Document.Wires);
        Assert.Equal(Loose(500, 300), wire.From);
        Assert.Equal(Loose(710, 400), wire.To);
        Assert.Equal(rig.Settings.DefaultWireRouting, wire.Routing);
        Assert.Equal([wire.Id], rig.Editor.SelectedIds);
        Assert.Equal(EditorTool.Wire, rig.View.ActiveTool);
        Assert.Equal(CanvasGestureKind.None, rig.Canvas.Gesture);
        AssertPoint(0, 0, rig.Camera.Offset);
        Assert.Empty(rig.PickerRequests);
        rig.Editor.Undo();
        Assert.Empty(rig.Editor.Document.Wires);
    }

    [Fact]
    public void AFreeWireReleasedOnANodeAttachesItsEndAtTheSnappedPort()
    {
        var (rig, _, b) = TwoNodes();
        rig.Key(CanvasKey.W);

        rig.Press(150, 300);
        rig.Move(302, 26);
        var overlay = rig.Canvas.GetOverlay();
        rig.Release(302, 26);

        AssertRect(295, -5, 110, 60, overlay.LinkTarget!.Value.Bounds);
        Assert.Equal(DiagramPortSide.West, Assert.Single(overlay.Ports, port => port.IsHot).Side);
        var wire = Assert.Single(rig.Editor.Document.Wires);
        Assert.Equal(Loose(150, 300), wire.From);
        Assert.Equal(new DiagramWireEnd.Attached(b, DiagramPortSide.West), wire.To);
        Assert.Equal([wire.Id], rig.Editor.SelectedIds);
    }

    [Fact]
    public void AClickOrShortDragWithTheWireToolOnEmptyCanvasAddsNothing()
    {
        var (rig, _, _) = TwoNodes();
        rig.Key(CanvasKey.W);
        rig.Editor.MarkSaved();

        rig.Click(500, 500);
        rig.Drag(500, 500, 530, 510);

        // The release lands within snapping reach of the node, yet the drag is too short to make a wire.
        rig.Drag(130, 25, 110, 25);

        Assert.Empty(rig.Editor.Document.Wires);
        Assert.Empty(rig.PickerRequests);
        Assert.False(rig.Editor.IsDirty);
        AssertPoint(0, 0, rig.Camera.Offset);
    }

    [Fact]
    public void FreeWireEndsSnapToTheGridUnlessAltIsHeldForThatEnd()
    {
        var rig = new CanvasTestRig();
        rig.Key(CanvasKey.W);

        rig.Drag(503, 297, 707, 402);
        rig.Drag(503, 597, 707, 702, CanvasModifiers.Alt);
        rig.Press(503, 897, CanvasModifiers.Alt);
        rig.Move(600, 950);
        rig.Release(707, 1002);

        var wires = rig.Editor.Document.Wires;
        Assert.Equal((Loose(500, 300), Loose(710, 400)), (wires[0].From, wires[0].To));
        Assert.Equal((Loose(503, 597), Loose(707, 702)), (wires[1].From, wires[1].To));
        Assert.Equal((Loose(503, 897), Loose(710, 1000)), (wires[2].From, wires[2].To));
    }

    [Fact]
    public void WireToolStillPansWithSpaceOrTheMiddleButton()
    {
        var rig = new CanvasTestRig();
        rig.Key(CanvasKey.W);

        rig.Press(600, 600, CanvasPointerButton.Middle, CanvasModifiers.None);
        rig.Move(620, 610);
        rig.Release(620, 610);
        rig.Key(CanvasKey.Space);
        rig.Drag(600, 600, 610, 620);
        rig.Canvas.KeyUp(CanvasKey.Space);

        Assert.Empty(rig.Editor.Document.Wires);
        AssertPoint(30, 30, rig.Camera.Offset);
    }

    [Fact]
    public void WireToolDragsTheSelectedWiresEndInsteadOfDrawingANewWire()
    {
        var (rig, _, b) = TwoNodes();
        var wire = rig.Editor.AddWire(Loose(500, 300), Loose(700, 300));
        rig.Key(CanvasKey.W);

        rig.Press(700, 300);
        Assert.Equal(CanvasGestureKind.Reconnect, rig.Canvas.Gesture);
        rig.Move(400, 100);
        rig.Release(302, 26);

        var updated = Assert.Single(rig.Editor.Document.Wires);
        Assert.Equal(Loose(500, 300), updated.From);
        Assert.Equal(new DiagramWireEnd.Attached(b, DiagramPortSide.West), updated.To);
        Assert.Equal(wire.Id, updated.Id);
    }

    [Fact]
    public void ReleasingOnEmptyCanvasOpensThePickerAndAShapeCompletesIt()
    {
        var (rig, a, _) = TwoNodes();

        OpenPicker(rig);
        var overlay = rig.Canvas.GetOverlay();
        Assert.True(rig.Canvas.IsPickerOpen);
        Assert.Empty(rig.Editor.Document.Wires);
        rig.Canvas.CompletePicker(DiagramNodeKind.Ellipse);

        var request = Assert.Single(rig.PickerRequests);
        AssertPoint(200, 200, request.ScreenPoint);
        AssertPoint(200, 200, request.WorldPoint);
        Assert.NotNull(overlay.PendingPath);
        Assert.Equal(new CanvasOverlayDot(new GeoPoint(200, 200), 4), overlay.PendingDrop);
        var node = Assert.Single(rig.Editor.SelectedNodes);
        Assert.Equal(DiagramNodeKind.Ellipse, node.Kind);
        var wire = Assert.Single(rig.Editor.Document.Wires);
        Assert.Equal(new DiagramWireEnd.Attached(a, DiagramPortSide.East), wire.From);
        Assert.Equal(node.Id, wire.To.AttachedNodeId);
        Assert.Equal([node.Id], rig.LabelEdits);
        Assert.False(rig.Canvas.IsPickerOpen);
        Assert.Equal(1, rig.PickerClosedCount);
    }

    [Fact]
    public void NoShapeKeepsALooseEndThroughEnterOrTheApi()
    {
        var (rig, _, _) = TwoNodes();

        OpenPicker(rig);
        Assert.True(rig.Key(CanvasKey.Enter));
        Assert.False(rig.Canvas.IsPickerOpen);

        // The new wire is selected, so its start handle would win over the port; deselect to drag a fresh wire.
        rig.Editor.ClearSelection();
        OpenPicker(rig);
        rig.Canvas.CompletePickerLooseEnd();

        Assert.Equal(2, rig.Editor.Document.Wires.Count);
        Assert.All(rig.Editor.Document.Wires, wire => Assert.Equal(new DiagramWireEnd.Loose(new GeoPoint(200, 200)), wire.To));
        Assert.False(rig.Canvas.IsPickerOpen);
    }

    [Fact]
    public void ThePickerIsDismissedByEscapeCancelAPressOrAContextRequest()
    {
        var (rig, _, _) = TwoNodes();

        OpenPicker(rig);
        Assert.True(rig.Key(CanvasKey.Escape));
        OpenPicker(rig);
        rig.Canvas.CancelPicker();
        OpenPicker(rig);
        rig.Click(600, 600);
        OpenPicker(rig);
        rig.Canvas.ContextRequested(new GeoPoint(600, 600));

        Assert.Empty(rig.Editor.Document.Wires);
        Assert.Equal(4, rig.PickerClosedCount);
        Assert.False(rig.Canvas.IsPickerOpen);
    }

    [Fact]
    public void PickerKeysPickShapesAndSwallowEverythingElse()
    {
        var (rig, _, _) = TwoNodes();
        OpenPicker(rig);

        Assert.True(rig.Key(CanvasKey.Z, CanvasModifiers.Control));
        Assert.True(rig.Key(CanvasKey.S));
        Assert.True(rig.Key(CanvasKey.V));
        Assert.True(rig.Key(CanvasKey.Space));
        Assert.True(rig.Canvas.IsPickerOpen);
        Assert.Equal(CanvasCursor.Default, rig.Canvas.Cursor);
        Assert.True(rig.Key(CanvasKey.D));

        Assert.False(rig.Canvas.IsPickerOpen);
        Assert.Equal(DiagramNodeKind.Diamond, Assert.Single(rig.Editor.SelectedNodes).Kind);
        Assert.Equal(EditorTool.Select, rig.View.ActiveTool);
    }

    [Fact]
    public void ThePickerRefusesSections()
    {
        var (rig, _, _) = TwoNodes();
        OpenPicker(rig);

        Assert.Throws<ArgumentException>(() => rig.Canvas.CompletePicker(DiagramNodeKind.Section));
        Assert.True(rig.Canvas.IsPickerOpen);
        Assert.Throws<InvalidOperationException>(() => new CanvasTestRig().Canvas.CompletePickerLooseEnd());
    }

    [Fact]
    public void AShortDropOnEmptyCanvasDiscardsTheWire()
    {
        var (rig, _, _) = TwoNodes();

        rig.Drag(100, 25, 120, 30);

        Assert.Empty(rig.Editor.Document.Wires);
        Assert.Empty(rig.PickerRequests);
    }

    [Fact]
    public void DraggingAWireEndToEmptyCanvasLeavesALooseEnd()
    {
        var (rig, _, b) = TwoNodes();
        var wireId = rig.AddWire(rig.Editor.Document.Nodes[0].Id, DiagramPortSide.East, b, DiagramPortSide.West);
        rig.Editor.Select(wireId);

        rig.Press(300, 25);
        Assert.Equal(CanvasGestureKind.Reconnect, rig.Canvas.Gesture);
        rig.Move(300, 300);
        Assert.Equal(wireId, rig.Canvas.GetOverlay().GhostWireId);
        rig.Release(300, 300);

        Assert.Equal(new DiagramWireEnd.Loose(new GeoPoint(300, 300)), rig.Editor.Document.GetWire(wireId).To);
    }

    [Fact]
    public void DraggingAWireStartOntoAnotherNodeReattachesIt()
    {
        var (rig, a, b) = TwoNodes();
        var c = rig.AddRect(500, 200, 100, 50);
        var wireId = rig.AddWire(a, DiagramPortSide.East, b, DiagramPortSide.West);
        rig.Editor.Select(wireId);

        rig.Drag(100, 25, 550, 225);

        var wire = rig.Editor.Document.GetWire(wireId);
        Assert.Equal(new DiagramWireEnd.Attached(c, null), wire.From);
        Assert.Equal(new DiagramWireEnd.Attached(b, DiagramPortSide.West), wire.To);
    }

    [Fact]
    public void DraggingTheEndsOfAFreeWireAttachesThemAndDraggingOffDetachesThem()
    {
        var (rig, a, b) = TwoNodes();
        var wireId = rig.Editor.AddWire(Loose(500, 300), Loose(700, 300)).Id;

        rig.Drag(700, 300, 302, 26);
        rig.Drag(500, 300, 98, 24);
        var attached = rig.Editor.Document.GetWire(wireId);
        rig.Drag(300, 25, 603, 497);
        rig.Drag(100, 25, 403, 497, CanvasModifiers.Alt);

        Assert.Equal(new DiagramWireEnd.Attached(a, DiagramPortSide.East), attached.From);
        Assert.Equal(new DiagramWireEnd.Attached(b, DiagramPortSide.West), attached.To);
        var detached = rig.Editor.Document.GetWire(wireId);
        Assert.Equal(Loose(403, 497), detached.From);
        Assert.Equal(Loose(600, 500), detached.To);
        Assert.True(detached.IsFree);
        Assert.Equal([wireId], rig.Editor.SelectedIds);
    }

    [Fact]
    public void ALooseEndDroppedOnTheOtherLooseEndChangesNothing()
    {
        var rig = new CanvasTestRig();
        var wireId = rig.Editor.AddWire(Loose(500, 300), Loose(700, 300)).Id;
        rig.Editor.MarkSaved();

        rig.Drag(700, 300, 502, 298);

        Assert.Equal(Loose(700, 300), rig.Editor.Document.GetWire(wireId).To);
        Assert.False(rig.Editor.IsDirty);
    }

    [Fact]
    public void ClickingAWireEndWithoutDraggingChangesNothing()
    {
        var (rig, a, b) = TwoNodes();
        var wireId = rig.AddWire(a, DiagramPortSide.East, b, DiagramPortSide.West);
        rig.Editor.Select(wireId);
        rig.Editor.MarkSaved();

        rig.Click(300, 25);

        Assert.False(rig.Editor.IsDirty);
        Assert.Equal([wireId], rig.Editor.SelectedIds);
    }

    private static (CanvasTestRig Rig, string A, string B) TwoNodes()
    {
        var rig = new CanvasTestRig();
        return (rig, rig.AddRect(0, 0, 100, 50), rig.AddRect(300, 0, 100, 50));
    }

    // Drags a new wire from the east port of the node at the origin to (200, 200).
    private static void OpenPicker(CanvasTestRig rig) => rig.Drag(100, 25, 200, 200);
}
