using CGrapher.Core.Camera;
using CGrapher.Core.Editing;
using CGrapher.Core.Geometry;
using CGrapher.Core.Interaction;
using CGrapher.Core.Model;
using CGrapher.Core.Settings;
using static CGrapher.Core.Tests.TestDiagrams;

namespace CGrapher.Core.Tests.Interaction;

public sealed class CanvasReadOnlyTests
{
    private const int Precision = 9;

    public static TheoryData<EditorTool> Tools => new()
    {
        EditorTool.Select,
        EditorTool.Wire,
        EditorTool.Rectangle,
        EditorTool.Section,
        EditorTool.Text,
    };

    public static TheoryData<CanvasKey, CanvasModifiers> EditingKeys => new()
    {
        { CanvasKey.Back, CanvasModifiers.None },
        { CanvasKey.Delete, CanvasModifiers.None },
        { CanvasKey.Escape, CanvasModifiers.None },
        { CanvasKey.Enter, CanvasModifiers.None },
        { CanvasKey.F2, CanvasModifiers.None },
        { CanvasKey.Right, CanvasModifiers.None },
        { CanvasKey.Up, CanvasModifiers.Shift },
        { CanvasKey.Number2, CanvasModifiers.Shift },
        { CanvasKey.M, CanvasModifiers.None },
        { CanvasKey.R, CanvasModifiers.None },
        { CanvasKey.H, CanvasModifiers.None },
        { CanvasKey.V, CanvasModifiers.None },
        { CanvasKey.A, CanvasModifiers.Control },
        { CanvasKey.G, CanvasModifiers.Control },
        { CanvasKey.G, CanvasModifiers.Control | CanvasModifiers.Shift },
        { CanvasKey.B, CanvasModifiers.Control },
        { CanvasKey.CloseBracket, CanvasModifiers.Control },
        { CanvasKey.OpenBracket, CanvasModifiers.Control },
        { CanvasKey.Z, CanvasModifiers.Control },
        { CanvasKey.V, CanvasModifiers.Control },
    };

    [Theory]
    [MemberData(nameof(Tools))]
    public void ALeftDragPansWhateverTheToolAndEditsNothing(EditorTool tool)
    {
        var (rig, id) = ReadOnlyRigWithSelectedRect();
        rig.View.ActiveTool = tool;
        var edits = CountContentChanges(rig.Editor);

        rig.Drag(50, 25, 80, 45);
        rig.Drag(400, 400, 420, 410);

        AssertPoint(50, 30, rig.Camera.Offset);
        AssertRect(0, 0, 100, 50, rig.Node(id).Bounds);
        Assert.Single(rig.Editor.Document.Nodes);
        Assert.Empty(rig.Editor.Document.Wires);
        Assert.Equal([id], rig.Editor.SelectedIds);
        Assert.Equal(tool, rig.View.ActiveTool);
        Assert.Equal(0, edits());
    }

    [Fact]
    public void TheCursorGrabsAndADragShowsGrabbing()
    {
        var rig = new CanvasTestRig();
        rig.AddRect(0, 0, 100, 50);
        rig.View.IsReadOnly = true;

        rig.Move(50, 25);
        Assert.Equal(CanvasCursor.Grab, rig.Canvas.Cursor);
        rig.Press(50, 25);
        rig.Move(60, 25);

        Assert.Equal(CanvasCursor.Grabbing, rig.Canvas.Cursor);
        Assert.Equal(CanvasGestureKind.Pan, rig.Canvas.Gesture);
    }

    [Fact]
    public void TheSelectionIsKeptButNoOverlayIsDrawnUntilReadOnlyEnds()
    {
        var rig = new CanvasTestRig();
        var a = rig.AddRect(0, 0, 100, 50);
        var b = rig.AddRect(300, 0, 100, 50);
        var wire = rig.AddWire(a, DiagramPortSide.East, b, DiagramPortSide.West);
        rig.Editor.Select(a);

        rig.View.IsReadOnly = true;
        rig.Move(50, 25);
        var onNode = rig.Canvas.GetOverlay();
        rig.Move(200, 27);
        var onWire = rig.Canvas.GetOverlay();
        rig.Click(600, 600);
        rig.View.IsReadOnly = false;
        var after = rig.Canvas.GetOverlay();

        Assert.Empty(onNode.SelectionOutlines);
        Assert.Empty(onNode.CornerHandles);
        Assert.Empty(onNode.Ports);
        Assert.Null(onWire.HoverWireId);
        Assert.Equal([a], rig.Editor.SelectedIds);
        Assert.Single(after.SelectionOutlines);
        Assert.Equal(4, after.CornerHandles.Count);
        Assert.Equal(wire, rig.Editor.Document.Wires.Single().Id);
    }

    [Fact]
    public void DoubleClicksAndEditLabelOpenNoLabelEditor()
    {
        var (rig, id) = ReadOnlyRigWithSelectedRect();

        rig.DoubleClick(50, 25);
        rig.DoubleClick(500, 500);
        rig.Canvas.EditLabel(id);

        Assert.Empty(rig.LabelEdits);
        Assert.Null(rig.Canvas.EditingObjectId);
        Assert.Single(rig.Editor.Document.Nodes);
    }

    [Fact]
    public void AContextRequestOpensNoMenuAndKeepsTheSelection()
    {
        var (rig, id) = ReadOnlyRigWithSelectedRect();

        rig.Canvas.ContextRequested(new GeoPoint(500, 500));
        rig.Press(500, 500, CanvasPointerButton.Right, CanvasModifiers.None);
        rig.Release(500, 500);

        Assert.Empty(rig.ContextMenus);
        Assert.Equal([id], rig.Editor.SelectedIds);
    }

    [Theory]
    [MemberData(nameof(EditingKeys))]
    public void EditingToolAndWindowKeysAreLeftToTheWindowAndChangeNothing(CanvasKey key, CanvasModifiers modifiers)
    {
        var (rig, id) = ReadOnlyRigWithSelectedRect();
        var edits = CountContentChanges(rig.Editor);

        Assert.False(rig.Key(key, modifiers));
        rig.TickUntilIdle();

        AssertRect(0, 0, 100, 50, rig.Node(id).Bounds);
        Assert.Equal([id], rig.Editor.SelectedIds);
        Assert.Equal(EditorTool.Select, rig.View.ActiveTool);
        Assert.True(rig.Settings.MinimapVisible);
        Assert.Empty(rig.LabelEdits);
        Assert.Equal(1, rig.Camera.Zoom);
        Assert.Equal(0, edits());
    }

    [Fact]
    public void ZoomFitWheelAndSpaceKeysStillMoveTheCamera()
    {
        var rig = new CanvasTestRig();
        rig.AddRect(0, 0, 100, 50);
        rig.AddRect(900, 0, 100, 50);
        rig.View.IsReadOnly = true;

        Assert.True(rig.Key(CanvasKey.Plus, CanvasModifiers.Control));
        rig.TickUntilIdle();
        Assert.Equal(CameraMath.ZoomStepFactor, rig.Camera.Zoom, Precision);
        Assert.True(rig.Key(CanvasKey.Subtract, CanvasModifiers.Control));
        rig.TickUntilIdle();
        Assert.Equal(1, rig.Camera.Zoom, Precision);
        rig.Wheel(500, 400, 0, -100, CanvasModifiers.Control);
        rig.TickUntilIdle();
        Assert.Equal(CameraMath.WheelZoomFactor(-100), rig.Camera.Zoom, Precision);
        Assert.True(rig.Key(CanvasKey.Number0, CanvasModifiers.Control));
        rig.TickUntilIdle();
        Assert.Equal(1, rig.Camera.Zoom, Precision);
        Assert.True(rig.Key(CanvasKey.Number1, CanvasModifiers.Shift));
        rig.TickUntilIdle();
        Assert.Equal(CameraMath.FitZoom(new GeoRect(0, 0, 1000, 50), CanvasTestRig.ViewportWidth, CanvasTestRig.ViewportHeight), rig.Camera.Zoom, Precision);
        Assert.True(rig.Key(CanvasKey.Space));
        Assert.True(rig.Canvas.KeyUp(CanvasKey.Space));
    }

    [Fact]
    public void EnteringReadOnlyCancelsTheRunningGestureAndClosesThePicker()
    {
        var rig = new CanvasTestRig();
        var id = rig.AddRect(0, 0, 100, 50);
        rig.Press(50, 25);
        rig.Move(150, 125);

        rig.View.IsReadOnly = true;
        rig.Release(150, 125);
        Assert.Equal(CanvasGestureKind.None, rig.Canvas.Gesture);
        AssertPoint(0, 0, rig.Node(id).Bounds.TopLeft);
        rig.View.IsReadOnly = false;
        rig.Editor.ClearSelection();
        rig.Drag(100, 25, 200, 200);
        Assert.True(rig.Canvas.IsPickerOpen);
        rig.View.IsReadOnly = true;

        Assert.False(rig.Canvas.IsPickerOpen);
        Assert.Equal(1, rig.PickerClosedCount);
        Assert.Empty(rig.Editor.Document.Wires);
    }

    [Fact]
    public void EnteringReadOnlyCommitsTheOpenLabelEditAndRecordsAPendingNudge()
    {
        var rig = new CanvasTestRig();
        var id = rig.AddRect(0, 0, 100, 50);
        rig.Editor.Select(id);
        rig.Key(CanvasKey.Right);
        rig.Canvas.EditLabel(id);
        var commits = rig.CommitRequestCount;

        rig.View.IsReadOnly = true;

        Assert.Equal(commits + 1, rig.CommitRequestCount);
        Assert.Null(rig.Canvas.NudgeCommitDueInMs);
        Assert.False(rig.Editor.HasPendingEdit);
        Assert.False(rig.Canvas.Tick(CanvasTestRig.FrameMs));
        AssertPoint(1, 0, rig.Node(id).Bounds.TopLeft);
    }

    [Fact]
    public void LeavingReadOnlyRestoresTheCameraAndEditing()
    {
        var rig = new CanvasTestRig();
        var id = rig.AddRect(0, 0, 100, 50);
        rig.Camera.Set(1.5, new GeoPoint(40, -20));

        rig.View.IsReadOnly = true;
        rig.Drag(50, 25, 250, 125);
        rig.Wheel(500, 400, 0, -100, CanvasModifiers.Control);
        rig.TickUntilIdle();
        rig.View.IsReadOnly = false;

        Assert.Equal(1.5, rig.Camera.Zoom);
        AssertPoint(40, -20, rig.Camera.Offset);
        Assert.Equal(1.5, rig.View.Zoom);
        rig.Camera.Set(1, default);
        rig.Drag(50, 25, 73, 37);
        AssertPoint(20, 10, rig.Node(id).Bounds.TopLeft);
        Assert.Equal([id], rig.Editor.SelectedIds);
    }

    [Fact]
    public void AReadOnlyFitFollowsTheViewportUntilTheCameraIsMovedByHand()
    {
        var rig = new CanvasTestRig();
        rig.AddRect(0, 0, 100, 50);
        rig.AddRect(900, 0, 100, 50);
        var content = new GeoRect(0, 0, 1000, 50);

        rig.View.IsReadOnly = true;
        rig.View.RequestFit();
        rig.Canvas.ViewportResized(2000, 1600);
        rig.TickUntilIdle();
        Assert.Equal(CameraMath.FitZoom(content, 2000, 1600), rig.Camera.Zoom, Precision);
        AssertPoint(500, 25, rig.Camera.CenterWorld);
        rig.Drag(500, 500, 600, 500);
        rig.TickUntilIdle();
        var zoom = rig.Camera.Zoom;
        rig.Canvas.ViewportResized(1200, 900);
        rig.TickUntilIdle();

        Assert.Equal(zoom, rig.Camera.Zoom);
    }

    [Fact]
    public void AFitOutsideReadOnlyDoesNotFollowTheViewport()
    {
        var rig = new CanvasTestRig();
        rig.AddRect(0, 0, 100, 50);
        rig.AddRect(900, 0, 100, 50);

        rig.View.RequestFit();
        rig.TickUntilIdle();
        var zoom = rig.Camera.Zoom;
        rig.Canvas.ViewportResized(2000, 1600);
        rig.TickUntilIdle();

        Assert.Equal(zoom, rig.Camera.Zoom);
    }

    private static (CanvasTestRig Rig, string Id) ReadOnlyRigWithSelectedRect()
    {
        var rig = new CanvasTestRig();
        var id = rig.AddRect(0, 0, 100, 50);
        rig.Editor.Select(id);
        rig.View.IsReadOnly = true;
        return (rig, id);
    }

    private static Func<int> CountContentChanges(DiagramEditor editor)
    {
        var count = 0;
        editor.Changed += (_, args) =>
        {
            if (args.ContentChanged || args.DocumentReplaced || args.CommandsChanged)
            {
                count++;
            }
        };

        return () => count;
    }
}
