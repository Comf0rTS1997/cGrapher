using CGrapher.Core.Editing;
using CGrapher.Core.Interaction;
using CGrapher.Core.Model;
using CGrapher.Core.Settings;
using static CGrapher.Core.Tests.TestDiagrams;

namespace CGrapher.Core.Tests.Interaction;

public sealed class CanvasKeyboardTests
{
    public static TheoryData<CanvasKey, EditorTool> ToolShortcuts => new()
    {
        { CanvasKey.V, EditorTool.Select },
        { CanvasKey.H, EditorTool.Pan },
        { CanvasKey.S, EditorTool.Section },
        { CanvasKey.W, EditorTool.Wire },
        { CanvasKey.R, EditorTool.Rectangle },
        { CanvasKey.U, EditorTool.RoundedRectangle },
        { CanvasKey.O, EditorTool.Ellipse },
        { CanvasKey.D, EditorTool.Diamond },
        { CanvasKey.X, EditorTool.Hexagon },
        { CanvasKey.P, EditorTool.Parallelogram },
        { CanvasKey.C, EditorTool.Cylinder },
        { CanvasKey.T, EditorTool.Text },
    };

    public static TheoryData<CanvasKey, CanvasModifiers> WindowShortcuts => new()
    {
        { CanvasKey.Z, CanvasModifiers.Control },
        { CanvasKey.Z, CanvasModifiers.Control | CanvasModifiers.Shift },
        { CanvasKey.Y, CanvasModifiers.Control },
        { CanvasKey.X, CanvasModifiers.Control },
        { CanvasKey.C, CanvasModifiers.Control },
        { CanvasKey.V, CanvasModifiers.Control },
        { CanvasKey.D, CanvasModifiers.Control },
        { CanvasKey.N, CanvasModifiers.Control },
        { CanvasKey.O, CanvasModifiers.Control },
        { CanvasKey.S, CanvasModifiers.Control },
        { CanvasKey.S, CanvasModifiers.Control | CanvasModifiers.Shift },
        { CanvasKey.E, CanvasModifiers.Control },
        { CanvasKey.Comma, CanvasModifiers.Control },
        { CanvasKey.Delete, CanvasModifiers.None },
    };

    [Theory]
    [MemberData(nameof(ToolShortcuts))]
    public void ToolShortcutsSwitchTheActiveTool(CanvasKey key, EditorTool expected)
    {
        var rig = new CanvasTestRig();
        rig.View.ActiveTool = expected == EditorTool.Select ? EditorTool.Pan : EditorTool.Select;

        Assert.True(rig.Key(key));

        Assert.Equal(expected, rig.View.ActiveTool);
    }

    [Fact]
    public void AltLettersAndUnmappedKeysAreNotHandled()
    {
        var rig = new CanvasTestRig();

        Assert.False(rig.Key(CanvasKey.R, CanvasModifiers.Alt));
        Assert.False(rig.Key(CanvasKey.Q));
        Assert.False(rig.Key(CanvasKey.None));
        Assert.Equal(EditorTool.Select, rig.View.ActiveTool);
    }

    [Theory]
    [MemberData(nameof(WindowShortcuts))]
    public void WindowLevelShortcutsAreLeftToTheWindow(CanvasKey key, CanvasModifiers modifiers)
    {
        var rig = new CanvasTestRig();
        var id = rig.AddRect(0, 0, 100, 50);
        rig.Editor.Select(id);

        Assert.False(rig.Key(key, modifiers));

        Assert.Single(rig.Editor.Document.Nodes);
        Assert.Equal([id], rig.Editor.SelectedIds);
        Assert.Equal(EditorTool.Select, rig.View.ActiveTool);
    }

    [Fact]
    public void EscapeResetsTheToolBeforeClearingTheSelection()
    {
        var rig = new CanvasTestRig();
        var id = rig.AddRect(0, 0, 100, 50);
        rig.Editor.Select(id);
        rig.View.ActiveTool = EditorTool.Ellipse;

        Assert.True(rig.Key(CanvasKey.Escape));
        Assert.Equal(EditorTool.Select, rig.View.ActiveTool);
        Assert.Equal([id], rig.Editor.SelectedIds);

        Assert.True(rig.Key(CanvasKey.Escape));
        Assert.Empty(rig.Editor.SelectedIds);
    }

    [Fact]
    public void BackspaceDeletesTheSelection()
    {
        var rig = new CanvasTestRig();
        var id = rig.AddRect(0, 0, 100, 50);
        rig.Editor.Select(id);

        Assert.True(rig.Key(CanvasKey.Back));

        Assert.Empty(rig.Editor.Document.Nodes);
    }

    [Fact]
    public void EnterAndF2EditTheLabelOfASingleSelection()
    {
        var rig = new CanvasTestRig();
        var a = rig.AddRect(0, 0, 100, 50);
        var b = rig.AddRect(200, 0, 100, 50);

        rig.Editor.Select(a);
        Assert.True(rig.Key(CanvasKey.Enter));
        rig.Canvas.LabelEditEnded();
        rig.Editor.Select(b);
        Assert.True(rig.Key(CanvasKey.F2));
        rig.Editor.Select([a, b]);
        Assert.False(rig.Key(CanvasKey.Enter));

        Assert.Equal([a, b], rig.LabelEdits);
        Assert.Equal(b, rig.Canvas.EditingObjectId);
    }

    [Fact]
    public void ArrowsNudgeByOneAndShiftArrowsByTen()
    {
        var rig = new CanvasTestRig();
        var id = rig.AddRect(0, 0, 100, 50);
        rig.Editor.Select(id);

        Assert.True(rig.Key(CanvasKey.Right));
        Assert.True(rig.Key(CanvasKey.Down, CanvasModifiers.Shift));
        Assert.True(rig.Key(CanvasKey.Left));

        AssertPoint(0, 10, rig.Node(id).Bounds.TopLeft);
    }

    [Fact]
    public void TickCommitsANudgeBurstAsOneUndoStepAfterTheDelay()
    {
        var rig = new CanvasTestRig();
        var id = rig.AddRect(0, 0, 100, 50);
        rig.Editor.Select(id);

        rig.Key(CanvasKey.Right);
        Assert.True(rig.Canvas.Tick(300));
        rig.Key(CanvasKey.Right, CanvasModifiers.Shift);
        Assert.Equal(DiagramEditor.NudgeCommitDelayMs, rig.Canvas.NudgeCommitDueInMs);
        Assert.Equal(1, rig.TickRequestCount);
        Assert.True(rig.Canvas.Tick(200));
        Assert.Equal(DiagramEditor.NudgeCommitDelayMs - 200, rig.Canvas.NudgeCommitDueInMs);
        Assert.True(rig.Canvas.Tick(199));
        Assert.False(rig.Canvas.Tick(1));
        Assert.Null(rig.Canvas.NudgeCommitDueInMs);

        rig.Editor.Undo();
        AssertPoint(0, 0, rig.Node(id).Bounds.TopLeft);
    }

    [Fact]
    public void ArrowsWithoutASelectionScheduleNothing()
    {
        var rig = new CanvasTestRig();

        Assert.True(rig.Key(CanvasKey.Up));

        Assert.Null(rig.Canvas.NudgeCommitDueInMs);
        Assert.False(rig.Canvas.Tick(CanvasTestRig.FrameMs));
    }

    [Fact]
    public void MTogglesTheMinimap()
    {
        var rig = new CanvasTestRig();

        Assert.True(rig.Key(CanvasKey.M));
        Assert.False(rig.Settings.MinimapVisible);
        Assert.True(rig.Key(CanvasKey.M));
        Assert.True(rig.Settings.MinimapVisible);
    }

    [Fact]
    public void ControlShortcutsSelectFormatReorderAndWrap()
    {
        var rig = new CanvasTestRig();
        var a = rig.AddRect(0, 0, 100, 50);
        var b = rig.AddRect(200, 0, 100, 50);

        Assert.True(rig.Key(CanvasKey.A, CanvasModifiers.Control));
        Assert.Equal(2, rig.Editor.SelectedIds.Count);
        Assert.True(rig.Key(CanvasKey.B, CanvasModifiers.Control));
        Assert.True(rig.Key(CanvasKey.I, CanvasModifiers.Control));
        Assert.True(rig.Key(CanvasKey.U, CanvasModifiers.Control));
        Assert.Equal(new DiagramTextStyle(true, true, true, null), rig.Node(a).TextStyle);

        rig.Editor.Select(a);
        Assert.True(rig.Key(CanvasKey.CloseBracket, CanvasModifiers.Control));
        Assert.Equal([b, a], rig.Editor.Document.Nodes.Select(node => node.Id));
        Assert.True(rig.Key(CanvasKey.OpenBracket, CanvasModifiers.Control));
        Assert.Equal([a, b], rig.Editor.Document.Nodes.Select(node => node.Id));

        Assert.True(rig.Key(CanvasKey.G, CanvasModifiers.Control | CanvasModifiers.Alt));
        var section = Assert.Single(rig.Editor.SelectedNodes);
        Assert.True(section.IsSection);
        Assert.Equal(section.Id, rig.Node(a).ParentId);
        Assert.True(rig.Key(CanvasKey.G, CanvasModifiers.Control | CanvasModifiers.Shift));
        Assert.DoesNotContain(rig.Editor.Document.Nodes, node => node.IsSection);
        Assert.Null(rig.Node(a).ParentId);
    }

    [Fact]
    public void ZoomShortcutsAnimateTheCamera()
    {
        var rig = new CanvasTestRig();
        var selected = rig.AddRect(0, 0, 100, 50);
        rig.AddRect(900, 0, 100, 50);
        rig.Editor.Select(selected);

        Assert.True(rig.Key(CanvasKey.Plus, CanvasModifiers.Control));
        rig.TickUntilIdle();
        Assert.Equal(1.25, rig.Camera.Zoom, 9);
        Assert.True(rig.Key(CanvasKey.Subtract, CanvasModifiers.Control));
        rig.TickUntilIdle();
        Assert.Equal(1, rig.Camera.Zoom, 9);
        Assert.True(rig.Key(CanvasKey.Number2, CanvasModifiers.Shift));
        rig.TickUntilIdle();
        AssertPoint(50, 25, rig.Camera.CenterWorld);
        Assert.True(rig.Key(CanvasKey.Number1, CanvasModifiers.Shift));
        rig.TickUntilIdle();
        AssertPoint(500, 25, rig.Camera.CenterWorld);
        Assert.True(rig.Key(CanvasKey.Number0, CanvasModifiers.Control));
        rig.TickUntilIdle();
        Assert.Equal(1, rig.Camera.Zoom, 9);
        Assert.Equal(1, rig.View.Zoom, 9);
    }

    [Fact]
    public void KeysDuringADragAreSwallowedExceptEscape()
    {
        var rig = new CanvasTestRig();
        var id = rig.AddRect(0, 0, 100, 50);
        rig.Press(50, 25);
        rig.Move(90, 45);

        Assert.True(rig.Key(CanvasKey.Back));
        Assert.True(rig.Key(CanvasKey.R));
        Assert.Single(rig.Editor.Document.Nodes);
        Assert.Equal(EditorTool.Select, rig.View.ActiveTool);

        Assert.True(rig.Key(CanvasKey.Escape));
        Assert.Equal(CanvasGestureKind.None, rig.Canvas.Gesture);
        AssertPoint(0, 0, rig.Node(id).Bounds.TopLeft);
    }

    [Fact]
    public void VirtualKeyCodesMapOntoCanvasKeys()
    {
        Assert.Equal(CanvasKey.A, CanvasKeys.FromVirtualKey(65));
        Assert.Equal(CanvasKey.Escape, CanvasKeys.FromVirtualKey(27));
        Assert.Equal(CanvasKey.Plus, CanvasKeys.FromVirtualKey(187));
        Assert.Equal(CanvasKey.None, CanvasKeys.FromVirtualKey(112));
    }
}
