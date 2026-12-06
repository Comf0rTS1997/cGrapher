using CGrapher.Core.Editing;
using CGrapher.Core.Interaction;
using CGrapher.Core.Model;
using CGrapher.Core.Settings;
using static CGrapher.Core.Tests.TestDiagrams;

namespace CGrapher.Core.Tests.Interaction;

/// <summary>Window commands that run mid-drag end the editor gesture, and the canvas drops its own gesture state at once.</summary>
public sealed class CanvasInterruptTests
{
    [Fact]
    public void DeleteDuringAResizeDropsTheGestureAndLaterPointerInputIsHarmless()
    {
        var rig = new CanvasTestRig();
        var id = rig.AddRect(0, 0, 160, 80);
        rig.Editor.Select(id);
        rig.Press(163, 83);
        rig.Move(300, 200);

        rig.Editor.DeleteSelection();

        Assert.Equal(CanvasGestureKind.None, rig.Canvas.Gesture);
        Assert.Equal(CanvasCursor.Default, rig.Canvas.Cursor);
        Assert.Empty(rig.Canvas.GetOverlay().CornerHandles);
        rig.Move(320, 220);
        rig.Release(320, 220);
        Assert.Empty(rig.Editor.Document.Nodes);
        rig.Editor.Undo();
        AssertRect(0, 0, 160, 80, rig.Node(id).Bounds);
    }

    [Fact]
    public void DeleteDuringAShiftMarqueeLeavesNoDeletedIdSelected()
    {
        var rig = new CanvasTestRig();
        var id = rig.AddRect(0, 0, 100, 50);
        rig.Editor.Select(id);
        rig.Press(500, 500, CanvasModifiers.Shift);
        rig.Move(520, 520, CanvasModifiers.Shift);

        rig.Editor.DeleteSelection();
        Assert.Equal(CanvasGestureKind.None, rig.Canvas.Gesture);
        Assert.Null(rig.Canvas.GetOverlay().Marquee);
        rig.Move(540, 540, CanvasModifiers.Shift);
        rig.Release(540, 540, CanvasModifiers.Shift);

        Assert.Empty(rig.Editor.SelectedIds);
        Assert.False(rig.Key(CanvasKey.Enter));
        Assert.Empty(rig.LabelEdits);
    }

    [Fact]
    public void DuplicateDuringAMoveDuplicatesTheRestoredNodesAsOneStep()
    {
        var rig = new CanvasTestRig();
        var id = rig.AddRect(0, 0, 100, 50);
        rig.Press(50, 25);
        rig.Move(150, 125);

        rig.Editor.Duplicate();
        rig.Move(250, 225);
        rig.Release(250, 225);

        Assert.Equal(CanvasGestureKind.None, rig.Canvas.Gesture);
        AssertPoint(0, 0, rig.Node(id).Bounds.TopLeft);
        AssertPoint(DiagramEditor.PasteOffset, DiagramEditor.PasteOffset, rig.Editor.Document.Nodes[1].Bounds.TopLeft);
        rig.Editor.Undo();
        AssertPoint(0, 0, Assert.Single(rig.Editor.Document.Nodes).Bounds.TopLeft);
    }

    [Fact]
    public void PasteDuringAMoveLeavesTheDraggedNodesWhereTheyStarted()
    {
        var rig = new CanvasTestRig();
        var id = rig.AddRect(0, 0, 100, 50);
        rig.Editor.Select(id);
        rig.Editor.Copy();
        rig.Press(50, 25);
        rig.Move(150, 125);

        rig.Editor.Paste();
        rig.Release(150, 125);

        Assert.Equal(CanvasGestureKind.None, rig.Canvas.Gesture);
        Assert.Empty(rig.Canvas.GetOverlay().Guides);
        AssertPoint(0, 0, rig.Node(id).Bounds.TopLeft);
        Assert.Equal(2, rig.Editor.Document.Nodes.Count);
    }

    [Fact]
    public void SaveDuringAMoveWritesAndMarksThePreDragState()
    {
        var rig = new CanvasTestRig();
        var id = rig.AddRect(0, 0, 100, 50);
        rig.Press(50, 25);
        rig.Move(150, 125);

        rig.Editor.Serialize();
        rig.Editor.MarkSaved();
        rig.Release(150, 125);

        Assert.False(rig.Editor.IsDirty);
        AssertPoint(0, 0, rig.Node(id).Bounds.TopLeft);
    }

    [Fact]
    public void ACommandDuringADrawDropsThePreviewAndRedraws()
    {
        var rig = new CanvasTestRig();
        rig.Editor.Select(rig.AddRect(600, 600, 100, 50));
        rig.View.ActiveTool = EditorTool.Rectangle;
        rig.Press(0, 0);
        rig.Move(100, 100);
        Assert.NotNull(rig.Canvas.GetOverlay().Draft);
        var redraws = rig.RedrawCount;

        rig.Editor.DeleteSelection();
        rig.Release(100, 100);

        Assert.Null(rig.Canvas.GetOverlay().Draft);
        Assert.True(rig.RedrawCount > redraws);
        Assert.Empty(rig.Editor.Document.Nodes);
        Assert.Equal(EditorTool.Rectangle, rig.View.ActiveTool);
    }

    [Fact]
    public void DeletingTheSourceOfADraggedWireDropsIt()
    {
        var rig = new CanvasTestRig();
        var a = rig.AddRect(0, 0, 100, 50);
        rig.Move(100, 25);
        rig.Press(100, 25);
        rig.Move(300, 25);
        Assert.Equal(CanvasGestureKind.Connect, rig.Canvas.Gesture);

        rig.Editor.Select(a);
        rig.Editor.DeleteSelection();

        Assert.Equal(CanvasGestureKind.None, rig.Canvas.Gesture);
        Assert.Null(rig.Canvas.GetOverlay().LinkPath);
        rig.Release(300, 25);
        Assert.Empty(rig.Editor.Document.Wires);
    }
}
