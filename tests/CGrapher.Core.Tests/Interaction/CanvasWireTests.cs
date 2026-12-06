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
    public void WireToolConnectsFromAnywhereOnANodeAndPansOnEmptyCanvas()
    {
        var (rig, a, b) = TwoNodes();
        rig.Key(CanvasKey.W);

        rig.Drag(50, 25, 350, 25);
        rig.Drag(600, 600, 620, 610);

        var wire = Assert.Single(rig.Editor.Document.Wires);
        Assert.Equal(new DiagramWireEnd.Attached(a, null), wire.From);
        Assert.Equal(new DiagramWireEnd.Attached(b, null), wire.To);
        AssertPoint(20, 10, rig.Camera.Offset);
        Assert.Equal(EditorTool.Wire, rig.View.ActiveTool);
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
