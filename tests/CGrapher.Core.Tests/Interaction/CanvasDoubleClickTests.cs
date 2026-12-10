using CGrapher.Core.Interaction;
using CGrapher.Core.Model;
using CGrapher.Core.Settings;
using static CGrapher.Core.Tests.TestDiagrams;

namespace CGrapher.Core.Tests.Interaction;

public sealed class CanvasDoubleClickTests
{
    private const double Quick = 100;
    private const double HalfBox = CanvasTestRig.DoubleClickBox / 2;
    private const double TouchHalfBox = CanvasDoubleClickLimits.TouchBoxSize / 2;

    // The reviewer's second tap came two input frames after the first press.
    private const double RolledTapGapMs = 32;
    private const double MouseNudge = 4;

    [Fact]
    public void DoubleClickOnAShapeSelectsItAndEditsItsLabel()
    {
        var rig = new CanvasTestRig();
        var id = rig.AddRect(0, 0, 100, 50);

        rig.DoubleClick(50, 25);

        Assert.Equal([id], rig.Editor.SelectedIds);
        Assert.Equal([id], rig.LabelEdits);
        Assert.Equal(id, rig.Canvas.EditingObjectId);
        Assert.Equal(id, rig.Canvas.GetOverlay().EditingObjectId);
    }

    [Fact]
    public void TheDoubleClickPressLeavesFocusToTheEditorAndItsReleaseKeepsTheEdit()
    {
        var rig = new CanvasTestRig();
        var id = rig.AddRect(0, 0, 100, 50);

        rig.Click(50, 25);
        Assert.Equal(1, rig.FocusRequestCount);
        rig.PressAfter(Quick, 50, 25);
        rig.Release(50, 25);

        Assert.Equal(1, rig.FocusRequestCount);
        Assert.Equal(0, rig.CommitRequestCount);
        Assert.Equal([id], rig.LabelEdits);
        Assert.Equal(id, rig.Canvas.EditingObjectId);
        Assert.Equal(CanvasGestureKind.None, rig.Canvas.Gesture);
    }

    [Fact]
    public void EveryPressIsJudgedWithItsIntervalAndOffset()
    {
        var rig = new CanvasTestRig();
        rig.AddRect(0, 0, 100, 50);
        var decisions = new List<CanvasDoubleClickDecision>();
        rig.Canvas.DoubleClickJudged += (_, decision) => decisions.Add(decision);
        const double FarX = 50 + HalfBox + 1;

        rig.Click(50, 25);
        rig.PressAfter(CanvasTestRig.DoubleClickMs + 1, 50, 25);
        rig.Release(50, 25);
        rig.PressAfter(Quick, FarX, 25);
        rig.Release(FarX, 25);
        rig.PressAfter(Quick, FarX, 25);
        rig.Release(FarX, 25);
        rig.Press(FarX, 25, CanvasPointerButton.Right, CanvasModifiers.None);

        Assert.Equal(
            [CanvasDoubleClickVerdict.First, CanvasDoubleClickVerdict.TooLate, CanvasDoubleClickVerdict.TooFar, CanvasDoubleClickVerdict.Paired, CanvasDoubleClickVerdict.Ineligible],
            decisions.Select(decision => decision.Verdict));
        Assert.Null(decisions[0].IntervalMs);
        Assert.Equal(CanvasTestRig.DoubleClickMs + 1, decisions[1].IntervalMs);
        AssertPoint(HalfBox + 1, 0, decisions[2].Offset!.Value);
        Assert.Equal(Quick, decisions[3].IntervalMs);
    }

    [Fact]
    public void ADragReportsOnceThatItBrokeThePendingPress()
    {
        var rig = new CanvasTestRig();
        var decisions = new List<CanvasDoubleClickVerdict>();
        rig.Canvas.DoubleClickJudged += (_, decision) => decisions.Add(decision.Verdict);

        rig.Press(500, 500);
        rig.Move(510, 500);
        rig.Move(520, 500);
        rig.Release(520, 500);

        Assert.Equal([CanvasDoubleClickVerdict.First, CanvasDoubleClickVerdict.Dragged], decisions);
    }

    [Fact]
    public void PressesFromInconsistentClocksAreJudgedOutOfOrder()
    {
        var first = new CanvasPointerInput(default, CanvasModifiers.None, 1000);

        var decision = CanvasTestRig.DoubleClickLimits.Judge(first, first with { TimestampMs = 999 });

        Assert.Equal(CanvasDoubleClickVerdict.OutOfOrder, decision.Verdict);
        Assert.Equal(-1, decision.IntervalMs);
    }

    [Fact]
    public void DoubleClickOnAShapeOfAMultiSelectionEditsOnlyThatShape()
    {
        var rig = new CanvasTestRig();
        var a = rig.AddRect(0, 0, 100, 50);
        var b = rig.AddRect(200, 0, 100, 50);
        rig.Editor.Select([a, b]);

        rig.DoubleClick(250, 25);

        Assert.Equal([b], rig.Editor.SelectedIds);
        Assert.Equal([b], rig.LabelEdits);
    }

    [Fact]
    public void DoubleClickOnAWireStrokeOrLabelEditsTheWire()
    {
        var rig = new CanvasTestRig();
        var a = rig.AddRect(0, 0, 100, 50);
        var b = rig.AddRect(300, 0, 100, 50);
        var wire = rig.AddWire(a, DiagramPortSide.East, b, DiagramPortSide.West);
        rig.Editor.SetLabel(wire, "yes");

        rig.DoubleClick(200, 25);
        rig.Canvas.LabelEditEnded();
        rig.Editor.ClearSelection();
        rig.DoubleClick(205, 33);

        Assert.Equal([wire, wire], rig.LabelEdits);
        Assert.Equal([wire], rig.Editor.SelectedIds);
    }

    [Fact]
    public void DoubleClickOnASectionTitleRenamesItAndOnItsBodyAddsText()
    {
        var rig = new CanvasTestRig();
        var section = rig.AddSection(0, 0, 400, 300);

        rig.DoubleClick(20, 20);
        Assert.Equal([section], rig.Editor.SelectedIds);
        rig.Canvas.LabelEditEnded();
        rig.DoubleClick(200, 200);

        Assert.Equal(section, rig.LabelEdits[0]);
        var text = rig.Node(rig.LabelEdits[1]);
        Assert.Equal(DiagramNodeKind.Text, text.Kind);
        Assert.Equal(section, text.ParentId);
        AssertRect(0, 0, 400, 300, rig.Node(section).Bounds);
    }

    [Fact]
    public void DoubleClickOnEmptyCanvasAddsATextNodeAndEditsIt()
    {
        var rig = new CanvasTestRig();

        rig.DoubleClick(500, 500);

        var text = Assert.Single(rig.Editor.Document.Nodes);
        Assert.Equal(DiagramNodeKind.Text, text.Kind);
        AssertRect(420, 480, 160, 40, text.Bounds);
        Assert.Equal([text.Id], rig.LabelEdits);
    }

    [Fact]
    public void DoubleClickPrefersAShapeOverTheSectionTitleUnderIt()
    {
        var rig = new CanvasTestRig();
        rig.AddSection(0, 0, 400, 300);
        var shape = rig.AddRect(10, 10, 100, 40);

        rig.DoubleClick(30, 20);

        Assert.Equal([shape], rig.LabelEdits);
        Assert.Equal([shape], rig.Editor.SelectedIds);
    }

    [Theory]
    [InlineData(EditorTool.Pan)]
    [InlineData(EditorTool.Wire)]
    public void PanAndWireToolsDoubleClickLabelsButAddNoText(EditorTool tool)
    {
        var rig = new CanvasTestRig();
        var id = rig.AddRect(0, 0, 100, 50);
        rig.View.ActiveTool = tool;

        rig.DoubleClick(500, 500);
        rig.DoubleClick(50, 25);

        Assert.Equal([id], rig.Editor.Document.Nodes.Select(node => node.Id));
        Assert.Equal([id], rig.LabelEdits);
    }

    [Fact]
    public void AQuickPressAfterADrawToolClickIsNoDoubleClick()
    {
        var rig = new CanvasTestRig();
        rig.View.ActiveTool = EditorTool.Rectangle;

        rig.Click(200, 100);
        rig.PressAfter(Quick, 200, 100);

        Assert.Equal(CanvasGestureKind.Move, rig.Canvas.Gesture);
        var node = Assert.Single(rig.Editor.Document.Nodes);
        Assert.Equal([node.Id], rig.LabelEdits);
    }

    [Fact]
    public void ADoubleClickWhileSpaceIsHeldPansInstead()
    {
        var rig = new CanvasTestRig();
        rig.AddRect(0, 0, 100, 50);
        rig.Key(CanvasKey.Space);

        rig.Click(50, 25);
        rig.PressAfter(Quick, 50, 25);

        Assert.Equal(CanvasGestureKind.Pan, rig.Canvas.Gesture);
        Assert.Empty(rig.LabelEdits);
    }

    [Fact]
    public void TheSecondPressOnAShapeStartsNoMove()
    {
        var rig = new CanvasTestRig();
        var id = rig.AddRect(0, 0, 100, 50);

        rig.Click(50, 25);
        rig.PressAfter(Quick, 50, 25);
        rig.Move(250, 125);
        rig.Release(250, 125);

        Assert.Equal(CanvasGestureKind.None, rig.Canvas.Gesture);
        AssertPoint(0, 0, rig.Node(id).Bounds.TopLeft);
        Assert.Equal([id], rig.LabelEdits);
    }

    [Fact]
    public void TheSecondPressOnEmptyCanvasStartsNoMarquee()
    {
        var rig = new CanvasTestRig();

        rig.Click(500, 500);
        rig.PressAfter(Quick, 500, 500);
        rig.Move(700, 700);

        Assert.Equal(CanvasGestureKind.None, rig.Canvas.Gesture);
        Assert.Null(rig.Canvas.GetOverlay().Marquee);
        var text = Assert.Single(rig.Editor.Document.Nodes);
        Assert.Equal([text.Id], rig.Editor.SelectedIds);
    }

    [Theory]
    [InlineData(CanvasTestRig.DoubleClickMs, true)]
    [InlineData(CanvasTestRig.DoubleClickMs + 1, false)]
    public void TheSecondPressMustComeWithinTheDoubleClickTime(double interval, bool doubleClicks)
    {
        var rig = new CanvasTestRig();
        var id = rig.AddRect(0, 0, 100, 50);

        rig.Click(50, 25);
        rig.PressAfter(interval, 50, 25);

        Assert.Equal(doubleClicks ? [id] : [], rig.LabelEdits);
        Assert.Equal(doubleClicks ? CanvasGestureKind.None : CanvasGestureKind.Move, rig.Canvas.Gesture);
    }

    [Theory]
    [InlineData(HalfBox, HalfBox, true)]
    [InlineData(-HalfBox, -HalfBox, true)]
    [InlineData(HalfBox + .5, 0, false)]
    [InlineData(0, -HalfBox - .5, false)]
    public void TheSecondPressMustLandInsideTheDoubleClickBox(double dx, double dy, bool doubleClicks)
    {
        var rig = new CanvasTestRig();
        var id = rig.AddRect(0, 0, 100, 50);

        rig.Click(50, 25);
        rig.PressAfter(Quick, 50 + dx, 25 + dy);

        Assert.Equal(doubleClicks ? [id] : [], rig.LabelEdits);
    }

    [Fact]
    public void ASlowSecondClickIsANormalClick()
    {
        var rig = new CanvasTestRig();
        var a = rig.AddRect(0, 0, 100, 50);
        var b = rig.AddRect(200, 0, 100, 50);

        rig.Click(500, 500);
        rig.PressAfter(CanvasTestRig.DoubleClickMs * 2, 500, 500);
        Assert.Equal(CanvasGestureKind.Marquee, rig.Canvas.Gesture);
        rig.Release(500, 500);
        rig.Editor.Select([a, b]);
        rig.Click(50, 25);
        rig.PressAfter(CanvasTestRig.DoubleClickMs * 2, 250, 25);
        rig.Release(250, 25);

        Assert.Equal(2, rig.Editor.Document.Nodes.Count);
        Assert.Equal([b], rig.Editor.SelectedIds);
        Assert.Empty(rig.LabelEdits);
    }

    [Fact]
    public void ADragBetweenTheClicksPreventsADoubleClick()
    {
        var rig = new CanvasTestRig();
        var id = rig.AddRect(0, 0, 100, 50);

        rig.Press(50, 25);
        rig.Move(60, 25);
        rig.Move(50, 25);
        rig.Release(50, 25);
        rig.PressAfter(Quick, 50, 25);

        Assert.Equal(CanvasGestureKind.Move, rig.Canvas.Gesture);
        Assert.Empty(rig.LabelEdits);
        AssertPoint(0, 0, rig.Node(id).Bounds.TopLeft);
    }

    [Fact]
    public void AThirdQuickPressStartsANewPair()
    {
        var rig = new CanvasTestRig();
        var id = rig.AddRect(0, 0, 100, 50);

        rig.DoubleClick(50, 25);
        rig.Canvas.LabelEditEnded();
        rig.PressAfter(Quick, 50, 25);
        Assert.Equal(CanvasGestureKind.Move, rig.Canvas.Gesture);
        rig.Release(50, 25);
        rig.PressAfter(Quick, 50, 25);

        Assert.Equal([id, id], rig.LabelEdits);
    }

    [Theory]
    [InlineData(CanvasPointerButton.Middle)]
    [InlineData(CanvasPointerButton.Right)]
    public void AnotherButtonBetweenTheClicksBreaksThePair(CanvasPointerButton button)
    {
        var rig = new CanvasTestRig();

        rig.Click(500, 500);
        rig.PressAfter(Quick / 2, 500, 500, button);
        rig.Release(500, 500);
        rig.PressAfter(Quick / 2, 500, 500);

        Assert.Equal(CanvasGestureKind.Marquee, rig.Canvas.Gesture);
        Assert.Empty(rig.Editor.Document.Nodes);
    }

    [Fact]
    public void ACancelledPressBreaksThePair()
    {
        var rig = new CanvasTestRig();
        var id = rig.AddRect(0, 0, 100, 50);

        rig.Press(50, 25);
        rig.Canvas.PointerCanceled();
        rig.PressAfter(Quick, 50, 25);

        Assert.Equal(CanvasGestureKind.Move, rig.Canvas.Gesture);
        Assert.DoesNotContain(id, rig.LabelEdits);
    }

    [Fact]
    public void ASecondPressOnAResizeHandleKeepsResizing()
    {
        var rig = new CanvasTestRig();
        var id = rig.AddRect(0, 0, 160, 80);
        rig.Editor.Select(id);

        rig.Click(163, 83);
        rig.PressAfter(Quick, 163, 83);
        rig.Move(203, 103);
        rig.Release(203, 103);

        Assert.Single(rig.Editor.Document.Nodes);
        Assert.Empty(rig.LabelEdits);
        AssertRect(0, 0, 200, 100, rig.Node(id).Bounds);
    }

    [Fact]
    public void ASecondPressOnASideOfTheSelectedNodeKeepsResizing()
    {
        var rig = new CanvasTestRig();
        var id = rig.AddRect(0, 0, 160, 80);
        rig.Editor.Select(id);

        rig.Click(157, 15);
        rig.PressAfter(Quick, 157, 15);
        rig.Move(197, 15);
        rig.Release(197, 15);

        Assert.Single(rig.Editor.Document.Nodes);
        Assert.Empty(rig.LabelEdits);
        AssertRect(0, 0, 200, 80, rig.Node(id).Bounds);
    }

    [Fact]
    public void LimitsRejectNegativeValuesAndPressesOutOfOrder()
    {
        var limits = CanvasTestRig.DoubleClickLimits;
        var first = new CanvasPointerInput(default, CanvasModifiers.None, 1000);

        Assert.Throws<ArgumentOutOfRangeException>(() => new CanvasDoubleClickLimits(0, 4, 4));
        Assert.Throws<ArgumentOutOfRangeException>(() => new CanvasDoubleClickLimits(500, -1, 4));
        Assert.False(limits.Pairs(first, first with { TimestampMs = 999 }));
        Assert.True(limits.Pairs(first, first));
    }

    [Theory]
    [InlineData(TouchHalfBox, TouchHalfBox, true)]
    [InlineData(-TouchHalfBox, 0, true)]
    [InlineData(TouchHalfBox + .5, 0, false)]
    [InlineData(0, -TouchHalfBox - .5, false)]
    public void ASecondFingerTapMayLandInTheWiderTouchBox(double dx, double dy, bool doubleClicks)
    {
        var rig = new CanvasTestRig { Device = CanvasPointerDevice.Touch };
        var id = rig.AddRect(0, 0, 100, 50);

        rig.Click(50, 25);
        rig.PressAfter(Quick, 50 + dx, 25 + dy);

        Assert.Equal(doubleClicks ? [id] : [], rig.LabelEdits);
    }

    [Fact]
    public void TheTouchBoxNeitherWidensMouseClicksNorTheTime()
    {
        var mouse = new CanvasTestRig();
        var shape = mouse.AddRect(0, 0, 100, 50);
        var touch = new CanvasTestRig { Device = CanvasPointerDevice.Touch };
        touch.AddRect(0, 0, 100, 50);

        mouse.Click(50, 25);
        mouse.PressAfter(Quick, 50 + TouchHalfBox, 25);
        touch.Click(50, 25);
        touch.PressAfter(CanvasTestRig.DoubleClickMs + 1, 50, 25);

        Assert.Empty(mouse.LabelEdits);
        Assert.Empty(touch.LabelEdits);
        Assert.Equal(CanvasGestureKind.Move, mouse.Canvas.Gesture);
        Assert.Equal([shape], mouse.Editor.SelectedIds);
    }

    [Fact]
    public void AFingerRollingWithinTheTouchBoxStillDoubleTaps()
    {
        var rig = new CanvasTestRig { Device = CanvasPointerDevice.Touch };
        rig.Editor.Settings.SnapToGrid = false;
        var id = rig.AddRect(0, 0, 100, 50);
        rig.Editor.MarkSaved();

        rig.Press(50, 25);
        rig.Move(50 + TouchHalfBox, 25);
        rig.Release(50 + TouchHalfBox, 25);
        rig.PressAfter(Quick, 50 + TouchHalfBox, 25);

        Assert.Equal([id], rig.LabelEdits);
        AssertPoint(0, 0, rig.Node(id).Bounds.TopLeft);
        Assert.False(rig.Editor.IsDirty);
    }

    [Fact]
    public void TheReviewersRolledDoubleTapMovesNothingAndRecordsNoStep()
    {
        var rig = new CanvasTestRig { Device = CanvasPointerDevice.Touch };
        rig.Editor.Settings.SnapToGrid = false;
        var id = rig.AddRect(0, 0, 100, 50);
        rig.Editor.MarkSaved();

        rig.Press(50, 25);
        rig.Move(56, 25);
        rig.Release(56, 25);
        rig.PressAfter(RolledTapGapMs, 56, 25);

        Assert.Equal([id], rig.LabelEdits);
        AssertPoint(0, 0, rig.Node(id).Bounds.TopLeft);
        Assert.False(rig.Editor.IsDirty);
        Assert.Empty(rig.Editor.MovingIds);
    }

    [Fact]
    public void AFingerDraggingPastTheTouchSlopStillMovesTheShape()
    {
        var rig = new CanvasTestRig { Device = CanvasPointerDevice.Touch };
        rig.Editor.Settings.SnapToGrid = false;
        var id = rig.AddRect(0, 0, 100, 50);

        rig.Press(50, 25);
        rig.Move(50 + TouchHalfBox + 1, 25);
        rig.Release(50 + TouchHalfBox + 1, 25);

        AssertPoint(TouchHalfBox + 1, 0, rig.Node(id).Bounds.TopLeft);
    }

    [Fact]
    public void AMouseDragJustPastItsSlopMovesTheShape()
    {
        var rig = new CanvasTestRig();
        rig.Editor.Settings.SnapToGrid = false;
        var id = rig.AddRect(0, 0, 100, 50);

        rig.Press(50, 25);
        rig.Move(50 + MouseNudge, 25);
        rig.Release(50 + MouseNudge, 25);

        AssertPoint(MouseNudge, 0, rig.Node(id).Bounds.TopLeft);
    }

    [Fact]
    public void AFingerRollingOnEmptyCanvasDrawsNoMarquee()
    {
        var rig = new CanvasTestRig { Device = CanvasPointerDevice.Touch };
        var id = rig.AddRect(0, 0, 100, 50);

        rig.Press(130, 80);
        rig.Move(125, 75);

        Assert.Equal(CanvasGestureKind.Marquee, rig.Canvas.Gesture);
        Assert.Null(rig.Canvas.GetOverlay().Marquee);
        rig.Move(95, 45);
        Assert.NotNull(rig.Canvas.GetOverlay().Marquee);
        Assert.Equal([id], rig.Editor.SelectedIds);
    }

    [Fact]
    public void AFingerRollingOnASectionBodyStillSelectsTheSection()
    {
        var rig = new CanvasTestRig { Device = CanvasPointerDevice.Touch };
        var section = rig.AddSection(0, 0, 400, 300);

        rig.Press(200, 200);
        rig.Move(200 + TouchHalfBox, 200);
        Assert.Equal(CanvasGestureKind.SectionPress, rig.Canvas.Gesture);
        rig.Release(200 + TouchHalfBox, 200);

        Assert.Equal([section], rig.Editor.SelectedIds);
    }
}
