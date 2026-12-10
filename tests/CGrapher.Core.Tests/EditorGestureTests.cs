using CGrapher.Core.Geometry;
using CGrapher.Core.Model;
using static CGrapher.Core.Tests.TestDiagrams;

namespace CGrapher.Core.Tests;

public sealed class EditorGestureTests
{
    [Fact]
    public void MovingIdsListTheDraggedNodesOnlyOncePastTheSlop()
    {
        var editor = NewEditor();
        var section = editor.AddNode(DiagramNodeKind.Section, new GeoPoint(240, 160));
        var inside = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(240, 160));
        var outside = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(900, 160));
        Assert.Equal(section.Id, editor.Document.GetNode(inside.Id).ParentId);

        editor.BeginMove(section.Id, new GeoPoint(10, 10), false);
        var pressed = editor.MovingIds.ToArray();
        editor.UpdateMove(new GeoPoint(60, 10), 1, false);
        var dragged = editor.MovingIds.ToHashSet();
        editor.EndMove();

        Assert.Empty(pressed);
        Assert.Equal(new HashSet<string> { section.Id, inside.Id }, dragged);
        Assert.DoesNotContain(outside.Id, dragged);
        Assert.Empty(editor.MovingIds);
    }

    [Fact]
    public void ResizeRespectsTheMinimumSize()
    {
        var editor = NewEditor();
        var node = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(80, 40));

        editor.BeginResize(node.Id, GeoCorner.SouthEast, new GeoPoint(160, 80));
        var bounds = editor.UpdateResize(new GeoPoint(10, 10), false, false);
        editor.EndResize();

        AssertRect(0, 0, 24, 24, bounds);
        AssertRect(0, 0, 24, 24, editor.Document.GetNode(node.Id).Bounds);
    }

    [Fact]
    public void ResizeFromTheNorthWestSnapsTheDraggedCorner()
    {
        var editor = NewEditor();
        var node = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(80, 40));

        editor.BeginResize(node.Id, GeoCorner.NorthWest, new GeoPoint(0, 0));

        AssertRect(-30, -20, 190, 100, editor.UpdateResize(new GeoPoint(-33, -17), false, false));
        AssertRect(-33, -17, 193, 97, editor.UpdateResize(new GeoPoint(-33, -17), false, true));
        editor.CancelResize();
        AssertRect(0, 0, 160, 80, editor.Document.GetNode(node.Id).Bounds);
    }

    [Fact]
    public void ShiftResizeKeepsTheAspectRatio()
    {
        var editor = NewEditor();
        var node = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(80, 40));

        editor.BeginResize(node.Id, GeoCorner.SouthEast, new GeoPoint(160, 80));

        AssertRect(0, 0, 200, 100, editor.UpdateResize(new GeoPoint(400, 100), true, false));
        AssertRect(0, 0, 160, 80, editor.UpdateResize(new GeoPoint(160, 300), true, false));
        editor.EndResize();
    }

    [Fact]
    public void ShiftResizeGrowsBackToTheMinimumKeepingTheRatioAndTheAnchor()
    {
        var editor = NewEditor();
        var node = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(80, 40));
        editor.SetNodeGeometry(node.Id, new GeoRect(0, 0, 200, 50));

        editor.BeginResize(node.Id, GeoCorner.SouthEast, new GeoPoint(200, 50));
        AssertRect(0, 0, 96, 24, editor.UpdateResize(new GeoPoint(5, 5), true, false));
        editor.CancelResize();
        editor.BeginResize(node.Id, GeoCorner.NorthWest, new GeoPoint(0, 0));
        AssertRect(104, 26, 96, 24, editor.UpdateResize(new GeoPoint(195, 45), true, false));
        editor.EndResize();
    }

    [Fact]
    public void ShiftResizedSectionsKeepTheirMinimumSize()
    {
        var editor = NewEditor();
        var section = editor.AddNode(DiagramNodeKind.Section, new GeoPoint(240, 160));

        editor.BeginResize(section.Id, GeoCorner.SouthEast, new GeoPoint(480, 320));
        editor.UpdateResize(new GeoPoint(5, 5), true, false);
        editor.EndResize();

        AssertRect(0, 0, 120, 80, editor.Document.GetNode(section.Id).Bounds);
    }

    [Fact]
    public void SectionsCannotShrinkBelowEighty()
    {
        var editor = NewEditor();
        var section = editor.AddNode(DiagramNodeKind.Section, new GeoPoint(240, 160));

        editor.BeginResize(section.Id, GeoCorner.SouthEast, new GeoPoint(480, 320));
        editor.UpdateResize(new GeoPoint(5, 5), false, false);
        editor.EndResize();

        AssertRect(0, 0, 80, 80, editor.Document.GetNode(section.Id).Bounds);
    }

    [Fact]
    public void ResizeFromTheEastSideSnapsTheRightEdgeAndKeepsTheHeight()
    {
        var editor = NewEditor();
        var node = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(80, 40));

        editor.BeginResize(node.Id, GeoSides.East, new GeoPoint(160, 40));

        AssertRect(0, 0, 230, 80, editor.UpdateResize(new GeoPoint(233, 70), false, false));
        AssertRect(0, 0, 233, 80, editor.UpdateResize(new GeoPoint(233, 70), false, true));
        editor.EndResize();
        AssertRect(0, 0, 233, 80, editor.Document.GetNode(node.Id).Bounds);
    }

    [Fact]
    public void ResizeFromTheWestSideMovesTheLeftEdgeAndKeepsTheRight()
    {
        var editor = NewEditor();
        var node = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(80, 40));

        editor.BeginResize(node.Id, GeoSides.West, new GeoPoint(0, 40));

        AssertRect(-30, 0, 190, 80, editor.UpdateResize(new GeoPoint(-27, 10), false, false));
        AssertRect(-27, 0, 187, 80, editor.UpdateResize(new GeoPoint(-27, 10), false, true));
        editor.CancelResize();
        AssertRect(0, 0, 160, 80, editor.Document.GetNode(node.Id).Bounds);
    }

    [Fact]
    public void ResizeFromTheNorthOrSouthSideChangesOnlyTheHeight()
    {
        var editor = NewEditor();
        var node = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(80, 40));

        editor.BeginResize(node.Id, GeoSides.North, new GeoPoint(80, 0));
        AssertRect(0, -20, 160, 100, editor.UpdateResize(new GeoPoint(10, -23), false, false));
        editor.CancelResize();
        editor.BeginResize(node.Id, GeoSides.South, new GeoPoint(80, 80));
        AssertRect(0, 0, 160, 120, editor.UpdateResize(new GeoPoint(300, 117), false, false));
        editor.EndResize();
    }

    [Fact]
    public void SideResizeStopsAtTheMinimumSizeWithoutCrossingTheOppositeSide()
    {
        var editor = NewEditor();
        var node = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(80, 40));

        editor.BeginResize(node.Id, GeoSides.East, new GeoPoint(160, 40));
        AssertRect(0, 0, 24, 80, editor.UpdateResize(new GeoPoint(-100, 40), false, false));
        editor.CancelResize();
        editor.BeginResize(node.Id, GeoSides.North, new GeoPoint(80, 0));
        AssertRect(0, 56, 160, 24, editor.UpdateResize(new GeoPoint(80, 500), false, false));
        editor.EndResize();
    }

    [Fact]
    public void ShiftSideResizeScalesTheOtherDimensionAboutTheCentre()
    {
        var editor = NewEditor();
        var node = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(80, 40));

        editor.BeginResize(node.Id, GeoSides.East, new GeoPoint(160, 40));
        AssertRect(0, -20, 240, 120, editor.UpdateResize(new GeoPoint(240, 90), true, false));
        editor.CancelResize();
        editor.BeginResize(node.Id, GeoSides.South, new GeoPoint(80, 80));
        AssertRect(-40, 0, 240, 120, editor.UpdateResize(new GeoPoint(0, 120), true, false));
        editor.CancelResize();
        editor.BeginResize(node.Id, GeoSides.West, new GeoPoint(0, 40));
        AssertRect(112, 28, 48, 24, editor.UpdateResize(new GeoPoint(200, 40), true, false));
        editor.EndResize();
    }

    [Theory]
    [InlineData(GeoSides.None)]
    [InlineData(GeoSides.West | GeoSides.East)]
    [InlineData(GeoSides.North | GeoSides.South | GeoSides.East)]
    [InlineData((GeoSides)16)]
    public void ResizeRejectsSidesThatAreNotOneSideOrCorner(GeoSides sides)
    {
        var editor = NewEditor();
        var node = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(80, 40));

        Assert.Throws<ArgumentOutOfRangeException>(() => editor.BeginResize(node.Id, sides, new GeoPoint(0, 0)));
        Assert.False(editor.IsGestureActive);
    }

    [Fact]
    public void ResizeWithoutMovementRecordsNothing()
    {
        var editor = NewEditor();
        var node = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(80, 40));
        editor.MarkSaved();

        editor.BeginResize(node.Id, GeoCorner.SouthEast, new GeoPoint(160, 80));
        editor.EndResize();

        Assert.False(editor.IsDirty);
    }

    [Fact]
    public void DrawCreatesASnappedNodeOfTheDraggedSize()
    {
        var editor = NewEditor();

        editor.BeginDraw(DiagramNodeKind.Rectangle, new GeoPoint(13, 17));
        AssertRect(10, 20, 90, 40, editor.UpdateDraw(new GeoPoint(97, 64), false, false));
        var node = editor.EndDraw(1);

        AssertRect(10, 20, 90, 40, node.Bounds);
        Assert.Equal([node.Id], editor.SelectedIds);
        Assert.Equal(DiagramColor.Blue, node.Color);
    }

    [Fact]
    public void ClickWithADrawToolPlacesADefaultSizeNodeCentredOnThePointer()
    {
        var editor = NewEditor();

        editor.BeginDraw(DiagramNodeKind.Ellipse, new GeoPoint(100, 100));
        editor.UpdateDraw(new GeoPoint(102, 103), false, false);
        var node = editor.EndDraw(1);

        AssertRect(30, 60, 150, 90, node.Bounds);
    }

    [Fact]
    public void ShiftDrawMakesASquareAndSmallDrawsGrowToTheMinimum()
    {
        var editor = NewEditor();

        editor.BeginDraw(DiagramNodeKind.Rectangle, new GeoPoint(0, 0));
        AssertRect(-50, 0, 50, 50, editor.UpdateDraw(new GeoPoint(-50, 20), true, false));
        editor.UpdateDraw(new GeoPoint(10, 100), false, false);
        var node = editor.EndDraw(1);

        AssertRect(0, 0, 24, 100, node.Bounds);
    }

    [Fact]
    public void DrawnTextIsBoldAndGrayAndDrawnSectionsAreNumbered()
    {
        var editor = NewEditor();

        editor.BeginDraw(DiagramNodeKind.Text, new GeoPoint(0, 0));
        var text = editor.EndDraw(1);
        editor.BeginDraw(DiagramNodeKind.Section, new GeoPoint(1000, 0));
        editor.UpdateDraw(new GeoPoint(1010, 10), false, false);
        var section = editor.EndDraw(1);

        Assert.True(text.TextStyle.Bold);
        Assert.Equal(DiagramColor.Gray, text.Color);
        Assert.Equal("Section 1", section.Label);
        AssertRect(1000, 0, 80, 80, section.Bounds);
    }

    [Fact]
    public void GesturesAreExclusiveAndMustBeStarted()
    {
        var editor = NewEditor();
        var node = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(80, 40));

        Assert.Throws<InvalidOperationException>(() => editor.UpdateMove(new GeoPoint(0, 0), 1, false));
        Assert.Throws<InvalidOperationException>(() => editor.EndResize());
        Assert.Throws<InvalidOperationException>(() => editor.UpdateMarquee(new GeoRect(0, 0, 1, 1)));
        editor.BeginMove(node.Id, new GeoPoint(0, 0), false);
        Assert.True(editor.IsGestureActive);
        Assert.Throws<InvalidOperationException>(() => editor.BeginDraw(DiagramNodeKind.Rectangle, new GeoPoint(0, 0)));
        editor.EndMove();
        Assert.False(editor.IsGestureActive);
    }

    [Fact]
    public void UndoDuringAMoveCancelsTheMoveFirst()
    {
        var editor = NewEditor();
        var first = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(80, 40));
        var second = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(480, 40));

        editor.BeginMove(second.Id, new GeoPoint(480, 40), false);
        editor.UpdateMove(new GeoPoint(880, 40), 1, false);
        editor.Undo();

        Assert.False(editor.IsGestureActive);
        Assert.Equal(first, Assert.Single(editor.Document.Nodes));
    }

    [Fact]
    public void ClickingOneOfSeveralSelectedNodesSelectsItAloneOnRelease()
    {
        var editor = NewEditor();
        var a = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(80, 40));
        var b = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(480, 40));
        editor.Select([a.Id, b.Id]);

        editor.BeginMove(a.Id, new GeoPoint(80, 40), false);
        Assert.Equal(2, editor.SelectedIds.Count);
        editor.EndMove();

        Assert.Equal([a.Id], editor.SelectedIds);
    }

    [Fact]
    public void ToggleClickAddsOrRemovesOnRelease()
    {
        var editor = NewEditor();
        var a = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(80, 40));
        var b = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(480, 40));

        editor.BeginMove(a.Id, new GeoPoint(80, 40), true);
        editor.EndMove();
        Assert.Equal(2, editor.SelectedIds.Count);

        editor.BeginMove(b.Id, new GeoPoint(480, 40), true);
        editor.EndMove();
        Assert.Equal([a.Id], editor.SelectedIds);
    }

    [Fact]
    public void DraggingAMultiSelectionMovesEveryRootTogether()
    {
        var editor = NewEditor();
        var a = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(80, 40));
        var b = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(480, 40));
        editor.Select([a.Id, b.Id]);

        editor.BeginMove(b.Id, new GeoPoint(480, 40), false);
        editor.UpdateMove(new GeoPoint(480, 240), 1, false);
        editor.EndMove();

        AssertPoint(0, 200, editor.Document.GetNode(a.Id).Bounds.TopLeft);
        AssertPoint(400, 200, editor.Document.GetNode(b.Id).Bounds.TopLeft);
        Assert.Equal(2, editor.SelectedIds.Count);
    }

    [Fact]
    public void MovingAFreeWireShiftsBothEndsSnapsItsBoundsAndRecordsOneStep()
    {
        var editor = NewEditor();
        var wire = editor.AddWire(Loose(3, 7), Loose(203, 107));

        editor.BeginMove(wire.Id, new GeoPoint(100, 50), false);
        editor.UpdateMove(new GeoPoint(144, 79), 1, false);
        var moving = editor.MovingIds.ToArray();
        editor.EndMove();
        var moved = editor.Document.GetWire(wire.Id);
        editor.Undo();
        var undone = editor.Document.GetWire(wire.Id);
        editor.Undo();

        Assert.Empty(moving);
        Assert.Equal((Loose(50, 40), Loose(250, 140)), (moved.From, moved.To));
        Assert.Equal(wire, undone);
        Assert.Empty(editor.Document.Wires);
    }

    [Fact]
    public void CancellingAMoveRestoresTheLooseEndsAndKeepsAttachedEnds()
    {
        var editor = NewEditor();
        var a = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(80, 40));
        var hanging = editor.AddWire(Attached(a.Id), Loose(400, 300));
        editor.Select([a.Id, hanging.Id]);

        editor.BeginMove(a.Id, new GeoPoint(80, 40), false);
        editor.UpdateMove(new GeoPoint(180, 140), 1, true);
        var moved = editor.Document.GetWire(hanging.Id);
        editor.CancelMove();

        Assert.Equal((Attached(a.Id), Loose(500, 400)), (moved.From, moved.To));
        Assert.Equal(hanging, editor.Document.GetWire(hanging.Id));
        AssertPoint(0, 0, editor.Document.GetNode(a.Id).Bounds.TopLeft);
    }

    [Fact]
    public void ClickingOneOfSeveralSelectedObjectsThroughAFreeWireSelectsItAlone()
    {
        var editor = NewEditor();
        var a = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(80, 40));
        var wire = editor.AddWire(Loose(300, 300), Loose(500, 300));
        editor.Select([a.Id, wire.Id]);

        editor.BeginMove(wire.Id, new GeoPoint(400, 300), false);
        editor.EndMove();

        Assert.Equal([wire.Id], editor.SelectedIds);
    }

    [Fact]
    public void NudgeShiftsTheLooseEndsOfSelectedWiresAsOneStep()
    {
        var editor = NewEditor();
        var a = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(80, 40));
        var free = editor.AddWire(Loose(300, 300), Loose(500, 300));
        var hanging = editor.AddWire(Attached(a.Id), Loose(400, 100));
        editor.Select([free.Id, hanging.Id]);

        editor.Nudge(1, 0);
        editor.Nudge(0, 10);
        editor.CompleteNudge();
        var nudgedFree = editor.Document.GetWire(free.Id);
        var nudgedHanging = editor.Document.GetWire(hanging.Id);
        editor.Undo();

        Assert.Equal((Loose(301, 310), Loose(501, 310)), (nudgedFree.From, nudgedFree.To));
        Assert.Equal((Attached(a.Id), Loose(401, 110)), (nudgedHanging.From, nudgedHanging.To));
        Assert.Equal(free, editor.Document.GetWire(free.Id));
        Assert.Equal(hanging, editor.Document.GetWire(hanging.Id));
    }

    [Fact]
    public void PointerMovesThatKeepTheSnappedOffsetChangeNothing()
    {
        var editor = NewEditor();
        var a = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(80, 40)).Id;
        var b = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(480, 40)).Id;
        editor.AddWire(Attached(a), Attached(b));
        editor.BeginMove(a, new GeoPoint(80, 40), false);
        editor.UpdateMove(new GeoPoint(92, 40), 1, false);
        var moved = editor.Document.GetNode(a);
        var version = editor.Document.ContentVersion;
        var wire = editor.Spatial.Wires[0];
        var contentChanges = 0;
        editor.Changed += (_, args) => contentChanges += args.ContentChanged ? 1 : 0;

        editor.UpdateMove(new GeoPoint(93, 41), 1, false);
        editor.UpdateMove(new GeoPoint(94, 39), 1, false);

        Assert.Same(moved, editor.Document.GetNode(a));
        Assert.Equal(version, editor.Document.ContentVersion);
        Assert.Same(wire, editor.Spatial.Wires[0]);
        Assert.Equal(0, contentChanges);
        editor.UpdateMove(new GeoPoint(97, 40), 1, false);
        AssertPoint(20, 0, editor.Document.GetNode(a).Bounds.TopLeft);
        Assert.Equal(1, contentChanges);
        editor.CancelMove();
        AssertPoint(0, 0, editor.Document.GetNode(a).Bounds.TopLeft);
    }

    [Fact]
    public void TheFirstMovePastTheSlopNotifiesEvenWhenSnappingKeepsTheNodeInPlace()
    {
        var editor = NewEditor();
        var a = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(80, 40)).Id;
        editor.BeginMove(a, new GeoPoint(80, 40), false);
        var contentChanges = 0;
        editor.Changed += (_, args) => contentChanges += args.ContentChanged ? 1 : 0;

        editor.UpdateMove(new GeoPoint(84, 40), 1, false);

        Assert.Equal(1, contentChanges);
        Assert.Contains(a, editor.MovingIds);
        AssertPoint(0, 0, editor.Document.GetNode(a).Bounds.TopLeft);
    }
}
