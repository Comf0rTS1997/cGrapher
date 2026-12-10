using CGrapher.Core.Geometry;
using CGrapher.Core.Interaction;
using CGrapher.Core.Model;
using CGrapher.Core.Settings;
using static CGrapher.Core.Tests.TestDiagrams;

namespace CGrapher.Core.Tests.Interaction;

public sealed class CanvasPointerTests
{
    [Fact]
    public void ClickWithAShapeToolPlacesADefaultNodeThenEditsItsLabelUnderTheSelectTool()
    {
        var rig = new CanvasTestRig();
        rig.View.ActiveTool = EditorTool.Rectangle;

        rig.Click(200, 100);

        var node = Assert.Single(rig.Editor.Document.Nodes);
        AssertRect(120, 60, 160, 80, node.Bounds);
        Assert.Equal([node.Id], rig.Editor.SelectedIds);
        Assert.Equal([node.Id], rig.LabelEdits);
        Assert.Equal(EditorTool.Select, rig.View.ActiveTool);
    }

    [Fact]
    public void ShiftDragDrawsASquareWithALivePreview()
    {
        var rig = new CanvasTestRig();
        rig.View.ActiveTool = EditorTool.Ellipse;

        rig.Press(0, 0, CanvasModifiers.Shift);
        rig.Move(100, 40, CanvasModifiers.Shift);
        var draft = rig.Canvas.GetOverlay().Draft;
        rig.Release(100, 40, CanvasModifiers.Shift);

        Assert.Equal(new CanvasOverlayDraft(DiagramNodeKind.Ellipse, new(0, 0, 100, 100)), draft);
        var node = Assert.Single(rig.Editor.Document.Nodes);
        Assert.Equal(DiagramNodeKind.Ellipse, node.Kind);
        AssertRect(0, 0, 100, 100, node.Bounds);
    }

    [Fact]
    public void AltDrawBypassesSnappingAndTheSectionToolDrawsSections()
    {
        var rig = new CanvasTestRig();
        rig.View.ActiveTool = EditorTool.Rectangle;
        rig.Drag(3, 3, 57, 33, CanvasModifiers.Alt);
        rig.View.ActiveTool = EditorTool.Section;
        rig.Drag(1000, 0, 1400, 300);

        var nodes = rig.Editor.Document.Nodes;
        AssertRect(0, 0, 57, 33, nodes[0].Bounds);
        Assert.True(nodes[1].IsSection);
        AssertRect(1000, 0, 400, 300, nodes[1].Bounds);
        Assert.Equal([nodes[0].Id, nodes[1].Id], rig.LabelEdits);
    }

    [Fact]
    public void MoveSnapsToTheGridAndAltBypassesIt()
    {
        var rig = new CanvasTestRig();
        var id = rig.AddRect(0, 0, 100, 50);

        rig.Drag(50, 25, 73, 37);
        AssertPoint(20, 10, rig.Node(id).Bounds.TopLeft);
        rig.Drag(70, 35, 93, 47, CanvasModifiers.Alt);
        AssertPoint(43, 22, rig.Node(id).Bounds.TopLeft);
    }

    [Fact]
    public void MoveShowsSmartGuidesUnlessAltIsHeld()
    {
        var rig = new CanvasTestRig();
        rig.AddRect(0, 0, 100, 50);
        var moving = rig.AddRect(300, 100, 100, 50);

        rig.Press(350, 125);
        rig.Move(52, 125);
        var guide = Assert.Single(rig.Canvas.GetOverlay().Guides);
        rig.Move(52, 125, CanvasModifiers.Alt);
        var bypassed = rig.Canvas.GetOverlay().Guides;
        rig.Release(52, 125, CanvasModifiers.Alt);

        Assert.Equal(0, guide.Start.X);
        Assert.Equal(0, guide.End.X);
        Assert.Empty(bypassed);
        AssertPoint(2, 100, rig.Node(moving).Bounds.TopLeft);
    }

    [Fact]
    public void DraggingIntoASectionHighlightsItAndParentsTheNodeOnDrop()
    {
        var rig = new CanvasTestRig();
        var section = rig.AddSection(0, 0, 400, 300);
        var id = rig.AddRect(500, 100, 100, 50);

        rig.Press(550, 125);
        rig.Move(150, 125);
        var dropTarget = rig.Canvas.GetOverlay().DropTarget;
        rig.Release(150, 125);
        Assert.Equal(section, rig.Node(id).ParentId);
        rig.Drag(150, 125, 650, 125);

        Assert.Equal(rig.Node(section).Bounds, dropTarget?.Bounds);
        Assert.Null(rig.Node(id).ParentId);
    }

    [Fact]
    public void ClickingOneNodeOfAMultiSelectionSelectsOnlyItOnRelease()
    {
        var rig = new CanvasTestRig();
        var a = rig.AddRect(0, 0, 100, 50);
        var b = rig.AddRect(200, 0, 100, 50);
        rig.Editor.Select([a, b]);

        rig.Press(50, 25);
        Assert.Equal(2, rig.Editor.SelectedIds.Count);
        rig.Release(50, 25);

        Assert.Equal([a], rig.Editor.SelectedIds);
    }

    [Fact]
    public void ShiftAndCtrlClicksToggleNodesAndWires()
    {
        var rig = new CanvasTestRig();
        var a = rig.AddRect(0, 0, 100, 50);
        var b = rig.AddRect(300, 0, 100, 50);
        var wire = rig.AddWire(a, DiagramPortSide.East, b, DiagramPortSide.West);

        rig.Click(50, 25);
        rig.Click(350, 25, CanvasModifiers.Shift);
        Assert.Equal(2, rig.Editor.SelectedIds.Count);
        rig.Click(200, 25, CanvasModifiers.Control);
        Assert.Equal(3, rig.Editor.SelectedIds.Count);
        rig.Click(50, 25, CanvasModifiers.Control);

        Assert.Equal(new HashSet<string> { b, wire }, rig.Editor.SelectedIds);
    }

    [Fact]
    public void AFreeWireDragsByItsBodyWithSnappingAndAltWhileAConnectedWireOnlySelects()
    {
        var rig = new CanvasTestRig();
        var a = rig.AddRect(0, 0, 100, 50);
        var b = rig.AddRect(300, 0, 100, 50);
        var connected = rig.AddWire(a, DiagramPortSide.East, b, DiagramPortSide.West);
        var free = rig.Editor.AddWire(Loose(500, 300), Loose(700, 300)).Id;
        rig.Editor.ClearSelection();

        rig.Move(600, 300);
        var freeCursor = rig.Canvas.Cursor;
        rig.Move(200, 25);
        var connectedCursor = rig.Canvas.Cursor;
        rig.Press(600, 300);
        var gesture = rig.Canvas.Gesture;
        rig.Move(611, 318);
        rig.Move(623, 337);
        rig.Release(623, 337);
        var snapped = rig.Editor.Document.GetWire(free);
        rig.Drag(620, 340, 633, 347, CanvasModifiers.Alt);
        rig.Drag(200, 25, 260, 125);

        Assert.Equal(CanvasCursor.Move, freeCursor);
        Assert.Equal(CanvasCursor.Hand, connectedCursor);
        Assert.Equal(CanvasGestureKind.Move, gesture);
        Assert.Equal((Loose(520, 340), Loose(720, 340)), (snapped.From, snapped.To));
        var unsnapped = rig.Editor.Document.GetWire(free);
        Assert.Equal((Loose(533, 347), Loose(733, 347)), (unsnapped.From, unsnapped.To));
        Assert.Equal(new DiagramWireEnd.Attached(a, DiagramPortSide.East), rig.Editor.Document.GetWire(connected).From);
        Assert.Equal([connected], rig.Editor.SelectedIds);
        rig.Editor.Undo();
        Assert.Equal((Loose(520, 340), Loose(720, 340)), (rig.Editor.Document.GetWire(free).From, rig.Editor.Document.GetWire(free).To));
    }

    [Fact]
    public void DraggingASelectionCarriesTheLooseEndsOfItsSelectedWires()
    {
        var rig = new CanvasTestRig();
        var a = rig.AddRect(0, 0, 100, 50);
        var free = rig.Editor.AddWire(Loose(300, 300), Loose(500, 300)).Id;
        var hanging = rig.Editor.AddWire(new DiagramWireEnd.Attached(a, DiagramPortSide.East), Loose(300, 100)).Id;
        var unselected = rig.Editor.AddWire(new DiagramWireEnd.Attached(a, DiagramPortSide.South), Loose(50, 400)).Id;

        rig.Click(50, 25);
        rig.Click(400, 300, CanvasModifiers.Shift);
        rig.Editor.AddToSelection([hanging]);
        rig.Drag(50, 25, 150, 125);

        AssertPoint(100, 100, rig.Node(a).Bounds.TopLeft);
        Assert.Equal((Loose(400, 400), Loose(600, 400)), (rig.Editor.Document.GetWire(free).From, rig.Editor.Document.GetWire(free).To));
        Assert.Equal(new DiagramWireEnd.Attached(a, DiagramPortSide.East), rig.Editor.Document.GetWire(hanging).From);
        Assert.Equal(Loose(400, 200), rig.Editor.Document.GetWire(hanging).To);
        Assert.Equal(Loose(50, 400), rig.Editor.Document.GetWire(unselected).To);
        Assert.Equal(new HashSet<string> { a, free, hanging }, rig.Editor.SelectedIds);
        rig.Editor.Undo();
        Assert.Equal(Loose(300, 300), rig.Editor.Document.GetWire(free).From);
        Assert.Equal(Loose(300, 100), rig.Editor.Document.GetWire(hanging).To);
        AssertPoint(0, 0, rig.Node(a).Bounds.TopLeft);
    }

    [Fact]
    public void EscapeCancelsAFreeWireMove()
    {
        var rig = new CanvasTestRig();
        var free = rig.Editor.AddWire(Loose(500, 300), Loose(700, 300)).Id;

        rig.Press(600, 300);
        rig.Move(700, 400);
        var moved = rig.Editor.Document.GetWire(free).From;
        rig.Key(CanvasKey.Escape);
        rig.Release(700, 400);

        Assert.Equal(Loose(600, 400), moved);
        Assert.Equal(Loose(500, 300), rig.Editor.Document.GetWire(free).From);
        Assert.Equal(CanvasGestureKind.None, rig.Canvas.Gesture);
    }

    [Fact]
    public void CornerResizeWithShiftKeepsTheAspectRatio()
    {
        var rig = new CanvasTestRig();
        var id = rig.AddRect(0, 0, 160, 80);
        rig.Editor.Select(id);

        rig.Press(163, 83);
        Assert.Equal(CanvasCursor.ResizeNorthwestSoutheast, rig.Canvas.Cursor);
        rig.Move(403, 103, CanvasModifiers.Shift);
        Assert.Equal(4, rig.Canvas.GetOverlay().CornerHandles.Count);
        rig.Release(403, 103, CanvasModifiers.Shift);

        AssertRect(0, 0, 200, 100, rig.Node(id).Bounds);
    }

    [Fact]
    public void EscapeCancelsAResizeAndRestoresTheBounds()
    {
        var rig = new CanvasTestRig();
        var id = rig.AddRect(0, 0, 160, 80);
        rig.Editor.Select(id);

        rig.Press(-3, -3);
        rig.Move(-50, -50);
        rig.Key(CanvasKey.Escape);
        rig.Release(-50, -50);

        AssertRect(0, 0, 160, 80, rig.Node(id).Bounds);
        Assert.Equal(CanvasGestureKind.None, rig.Canvas.Gesture);
    }

    [Fact]
    public void EscapeCancelsAMoveOfTheWholeSelection()
    {
        var rig = new CanvasTestRig();
        var a = rig.AddRect(0, 0, 100, 50);
        var b = rig.AddRect(200, 0, 100, 50);
        rig.Editor.Select([a, b]);

        rig.Press(50, 25);
        rig.Move(150, 125);
        AssertPoint(100, 100, rig.Node(a).Bounds.TopLeft);
        rig.Key(CanvasKey.Escape);
        rig.Move(170, 145);
        rig.Release(170, 145);

        AssertPoint(0, 0, rig.Node(a).Bounds.TopLeft);
        AssertPoint(200, 0, rig.Node(b).Bounds.TopLeft);
        Assert.False(rig.Editor.IsGestureActive);
    }

    [Fact]
    public void SectionBodyClickSelectsTheSectionAndShiftClickTogglesIt()
    {
        var rig = new CanvasTestRig();
        var section = rig.AddSection(0, 0, 400, 300);

        rig.Click(200, 200);
        Assert.Equal([section], rig.Editor.SelectedIds);
        rig.Click(200, 200, CanvasModifiers.Shift);

        Assert.Empty(rig.Editor.SelectedIds);
    }

    [Fact]
    public void UnselectedSectionBodyDragBecomesAMarquee()
    {
        var rig = new CanvasTestRig();
        var section = rig.AddSection(0, 0, 400, 300);
        var inside = rig.AddRect(100, 100, 50, 50);

        rig.Press(80, 80);
        Assert.Equal(CanvasGestureKind.SectionPress, rig.Canvas.Gesture);
        rig.Move(82, 81);
        Assert.Equal(CanvasGestureKind.SectionPress, rig.Canvas.Gesture);
        rig.Move(120, 120);
        Assert.Equal(CanvasGestureKind.Marquee, rig.Canvas.Gesture);
        Assert.Equal(new GeoRect(80, 80, 40, 40), rig.Canvas.GetOverlay().Marquee);
        rig.Release(120, 120);

        Assert.Equal([inside], rig.Editor.SelectedIds);
        AssertRect(0, 0, 400, 300, rig.Node(section).Bounds);
    }

    [Fact]
    public void SelectedSectionBodyDragMovesTheSectionWithItsContentsAndSnaps()
    {
        var rig = new CanvasTestRig();
        var section = rig.AddSection(0, 0, 400, 300);
        var inside = rig.AddRect(100, 100, 50, 50);
        rig.Editor.Select(section);

        rig.Press(80, 80);
        Assert.Equal(CanvasGestureKind.Move, rig.Canvas.Gesture);
        rig.Move(103, 117);
        rig.Release(103, 117);

        AssertPoint(20, 40, rig.Node(section).Bounds.TopLeft);
        AssertPoint(120, 140, rig.Node(inside).Bounds.TopLeft);
        Assert.Equal(section, rig.Node(inside).ParentId);
        Assert.Equal([section], rig.Editor.SelectedIds);
    }

    [Fact]
    public void SelectedSectionDragShowsGuidesAndDropsIntoAnOuterSection()
    {
        var rig = new CanvasTestRig();
        var outer = rig.AddSection(0, 0, 1000, 700);
        rig.AddRect(600, 100, 50, 50);
        var inner = rig.AddSection(1200, 100, 200, 150);
        var shape = rig.AddRect(1250, 150, 50, 50);
        rig.Editor.Select(inner);

        rig.Press(1350, 200);
        rig.Move(420, 200);
        var overlay = rig.Canvas.GetOverlay();
        rig.Release(420, 200);

        Assert.Equal(rig.Node(outer).Bounds, overlay.DropTarget?.Bounds);
        Assert.Contains(overlay.Guides, guide => guide.Start.Y == 100 && guide.End.Y == 100);
        Assert.Equal(outer, rig.Node(inner).ParentId);
        Assert.Equal(inner, rig.Node(shape).ParentId);
        AssertPoint(270, 100, rig.Node(inner).Bounds.TopLeft);
    }

    [Fact]
    public void ClickOnASelectedSectionBodySelectsOnlyItAndShiftClickTogglesIt()
    {
        var rig = new CanvasTestRig();
        var section = rig.AddSection(0, 0, 400, 300);
        var other = rig.AddRect(600, 0, 100, 50);
        rig.Editor.Select([section, other]);

        rig.Press(200, 200);
        Assert.Equal(2, rig.Editor.SelectedIds.Count);
        rig.Release(200, 200);
        Assert.Equal([section], rig.Editor.SelectedIds);
        rig.Click(200, 200, CanvasModifiers.Control);

        Assert.Empty(rig.Editor.SelectedIds);
        AssertRect(0, 0, 400, 300, rig.Node(section).Bounds);
    }

    [Fact]
    public void TheCursorOverASectionBodyShowsMoveOnlyOnceTheSectionIsSelected()
    {
        var rig = new CanvasTestRig();
        rig.AddSection(0, 0, 400, 300);

        rig.Move(200, 200);
        var unselected = rig.Canvas.Cursor;
        rig.Click(200, 200);

        Assert.Equal(CanvasCursor.Default, unselected);
        Assert.Equal(CanvasCursor.Move, rig.Canvas.Cursor);
    }

    [Fact]
    public void ShiftDragOnASelectedSectionBodyDrawsAnAdditiveMarquee()
    {
        var rig = new CanvasTestRig();
        var section = rig.AddSection(0, 0, 400, 300);
        var inside = rig.AddRect(100, 100, 50, 50);
        rig.Editor.Select(section);

        rig.Drag(80, 80, 160, 160, CanvasModifiers.Shift);

        Assert.Equal(new HashSet<string> { section, inside }, rig.Editor.SelectedIds);
        AssertRect(0, 0, 400, 300, rig.Node(section).Bounds);
    }

    [Fact]
    public void PressesOnTheClippedAwayPartOfAShapeMissIt()
    {
        var rig = new CanvasTestRig();
        var section = rig.AddSection(0, 0, 400, 300);
        var shape = rig.AddRect(340, 100, 100, 50);
        Assert.Equal(section, rig.Node(shape).ParentId);

        rig.Move(420, 125);
        var clippedCursor = rig.Canvas.Cursor;
        rig.Click(420, 125);
        Assert.Empty(rig.Editor.SelectedIds);
        rig.Click(380, 125);
        Assert.Equal([shape], rig.Editor.SelectedIds);
        rig.Editor.ClearSelection();
        rig.DoubleClick(420, 125);

        Assert.Equal(CanvasCursor.Default, clippedCursor);
        var text = rig.Node(Assert.Single(rig.LabelEdits));
        Assert.Equal(DiagramNodeKind.Text, text.Kind);
    }

    [Fact]
    public void MarqueeCatchesShapesByOverlapAndSectionsOnlyWhenEnclosed()
    {
        var rig = new CanvasTestRig();
        var a = rig.AddRect(0, 0, 100, 50);
        var section = rig.AddSection(300, 0, 200, 200);

        rig.Press(-20, -20);
        rig.Move(350, 100);
        Assert.Equal([a], rig.Editor.SelectedIds);
        rig.Move(520, 220);
        rig.Release(520, 220);

        Assert.Equal(new HashSet<string> { a, section }, rig.Editor.SelectedIds);
    }

    [Fact]
    public void MarqueeCatchesEnclosedWiresAndTheMixedSelectionMovesTogether()
    {
        var rig = new CanvasTestRig();
        var a = rig.AddRect(0, 0, 100, 50);
        var b = rig.AddRect(300, 0, 100, 50);
        var connected = rig.AddWire(a, DiagramPortSide.East, b, DiagramPortSide.West);
        var hanging = rig.Editor.AddWire(new DiagramWireEnd.Attached(b, DiagramPortSide.South), Loose(350, 200)).Id;
        var free = rig.Editor.AddWire(Loose(500, 100), Loose(700, 200)).Id;
        rig.Editor.ClearSelection();

        rig.Drag(-20, -20, 420, 120);
        var caught = rig.Editor.SelectedIds.ToHashSet();
        rig.Drag(480, 80, 720, 220, CanvasModifiers.Shift);
        var added = rig.Editor.SelectedIds.ToHashSet();
        rig.Drag(50, 25, 150, 125);

        Assert.Equal(new HashSet<string> { a, b, connected }, caught);
        Assert.Equal(new HashSet<string> { a, b, connected, free }, added);
        AssertPoint(100, 100, rig.Node(a).Bounds.TopLeft);
        AssertPoint(400, 100, rig.Node(b).Bounds.TopLeft);
        Assert.Equal((Loose(600, 200), Loose(800, 300)), (rig.Editor.Document.GetWire(free).From, rig.Editor.Document.GetWire(free).To));
        Assert.Equal(Loose(350, 200), rig.Editor.Document.GetWire(hanging).To);
        Assert.Equal(new DiagramWireEnd.Attached(a, DiagramPortSide.East), rig.Editor.Document.GetWire(connected).From);
    }

    [Fact]
    public void CtrlASelectsWiresTooSoDeletingClearsTheCanvas()
    {
        var rig = new CanvasTestRig();
        var a = rig.AddRect(0, 0, 100, 50);
        rig.Editor.AddWire(new DiagramWireEnd.Attached(a, DiagramPortSide.East), Loose(300, 200));
        rig.Editor.AddWire(Loose(500, 100), Loose(700, 200));
        rig.Editor.ClearSelection();

        rig.Key(CanvasKey.A, CanvasModifiers.Control);
        var selected = rig.Editor.SelectedIds.Count;

        // The Delete key itself runs the window's Delete command, which calls the same editor operation as Backspace.
        rig.Key(CanvasKey.Back);

        Assert.Equal(3, selected);
        Assert.Empty(rig.Editor.Document.Nodes);
        Assert.Empty(rig.Editor.Document.Wires);
    }

    [Fact]
    public void ShiftMarqueeAddsToTheSelection()
    {
        var rig = new CanvasTestRig();
        var a = rig.AddRect(0, 0, 100, 50);
        var far = rig.AddRect(700, 0, 50, 50);
        rig.Editor.Select(far);

        rig.Drag(-20, -20, 150, 100, CanvasModifiers.Shift);

        Assert.Equal(new HashSet<string> { a, far }, rig.Editor.SelectedIds);
    }

    [Fact]
    public void PlainMarqueeOnEmptyCanvasClearsTheSelection()
    {
        var rig = new CanvasTestRig();
        rig.Editor.Select(rig.AddRect(0, 0, 100, 50));

        rig.Drag(500, 500, 600, 600);

        Assert.Empty(rig.Editor.SelectedIds);
    }

    [Fact]
    public void UndoDuringADragDropsTheGestureWithoutErrors()
    {
        var rig = new CanvasTestRig();
        rig.AddRect(0, 0, 100, 50);

        rig.Press(50, 25);
        rig.Move(150, 25);
        rig.Editor.Undo();
        rig.Move(250, 25);
        rig.Release(250, 25);

        Assert.Equal(CanvasGestureKind.None, rig.Canvas.Gesture);
        Assert.False(rig.Editor.IsGestureActive);
    }

    [Fact]
    public void PointerCancelRestoresAMoveAndRightPressesStartNothing()
    {
        var rig = new CanvasTestRig();
        var id = rig.AddRect(0, 0, 100, 50);

        rig.Press(50, 25, CanvasPointerButton.Right, CanvasModifiers.None);
        Assert.Equal(CanvasGestureKind.None, rig.Canvas.Gesture);
        rig.Press(50, 25);
        rig.Move(150, 25);
        rig.Canvas.PointerCanceled();

        AssertPoint(0, 0, rig.Node(id).Bounds.TopLeft);
        Assert.Equal(CanvasGestureKind.None, rig.Canvas.Gesture);
        Assert.Equal(2, rig.FocusRequestCount);
    }

    [Fact]
    public void PointerMovesReportTheCursorWorldPosition()
    {
        var rig = new CanvasTestRig();
        rig.Camera.Set(2, new(100, 50));

        rig.Move(300, 250);

        AssertPoint(100, 100, rig.View.CursorWorldPosition);
    }
}
