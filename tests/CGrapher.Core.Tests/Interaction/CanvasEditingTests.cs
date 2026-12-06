using CGrapher.Core.Geometry;
using CGrapher.Core.Interaction;
using CGrapher.Core.Model;
using static CGrapher.Core.Tests.TestDiagrams;

namespace CGrapher.Core.Tests.Interaction;

public sealed class CanvasEditingTests
{
    [Fact]
    public void PressingWhileALabelIsOpenAsksForACommitFirst()
    {
        var rig = new CanvasTestRig();
        var id = rig.AddRect(0, 0, 100, 50);
        var events = new List<string>();
        rig.DoubleClick(50, 25);

        // Like the view, the commit closes the editor synchronously.
        rig.Canvas.LabelEditCommitRequested += (_, _) =>
        {
            events.Add("commit");
            rig.Canvas.LabelEditEnded();
        };
        rig.Canvas.FocusRequested += (_, _) => events.Add("focus");

        rig.Click(500, 500);
        rig.Click(500, 500);

        Assert.Equal(["commit", "focus", "focus"], events);
        Assert.Null(rig.Canvas.EditingObjectId);
        Assert.Equal([id], rig.LabelEdits);
    }

    [Fact]
    public void APressNeverFocusesTheCanvasWhileALabelEditStaysOpen()
    {
        var rig = new CanvasTestRig();
        var id = rig.AddRect(0, 0, 100, 50);
        rig.Canvas.EditLabel(id);

        rig.Click(500, 500);
        rig.Press(500, 500, CanvasPointerButton.Right, CanvasModifiers.None);

        Assert.Equal(2, rig.CommitRequestCount);
        Assert.Equal(0, rig.FocusRequestCount);
        Assert.Equal(id, rig.Canvas.EditingObjectId);
    }

    [Fact]
    public void ContextRequestsSelectTheHitItemAndReportTheTarget()
    {
        var rig = new CanvasTestRig();
        var section = rig.AddSection(0, 0, 400, 300);
        var a = rig.AddRect(20, 100, 100, 50);
        var b = rig.AddRect(250, 100, 100, 50);
        var wire = rig.AddWire(a, DiagramPortSide.East, b, DiagramPortSide.West);

        rig.Canvas.ContextRequested(new GeoPoint(70, 125));
        Assert.Equal([a], rig.Editor.SelectedIds);
        rig.Canvas.ContextRequested(new GeoPoint(185, 125));
        Assert.Equal([wire], rig.Editor.SelectedIds);
        rig.Canvas.ContextRequested(new GeoPoint(200, 250));
        Assert.Equal([section], rig.Editor.SelectedIds);
        rig.Canvas.ContextRequested(new GeoPoint(700, 700));

        Assert.Empty(rig.Editor.SelectedIds);
        Assert.Equal(
            [CanvasContextTarget.Node, CanvasContextTarget.Wire, CanvasContextTarget.Section, CanvasContextTarget.Canvas],
            rig.ContextMenus.Select(menu => menu.Target));
        Assert.Equal([a, wire, section, null], rig.ContextMenus.Select(menu => menu.ObjectId));
    }

    [Fact]
    public void ContextRequestKeepsAMultiSelectionThatContainsTheItem()
    {
        var rig = new CanvasTestRig();
        var a = rig.AddRect(0, 0, 100, 50);
        var b = rig.AddRect(200, 0, 100, 50);
        rig.Editor.Select([a, b]);
        rig.Camera.Set(2, new GeoPoint(100, 100));

        rig.Canvas.ContextRequested(new GeoPoint(200, 150));

        Assert.Equal(2, rig.Editor.SelectedIds.Count);
        var menu = Assert.Single(rig.ContextMenus);
        AssertPoint(200, 150, menu.ScreenPoint);
        AssertPoint(50, 25, menu.WorldPoint);
    }

    [Fact]
    public void EditLabelOpensTheEditorForTheObjectAfterCommittingAnOpenOne()
    {
        var rig = new CanvasTestRig();
        var node = rig.AddRect(0, 0, 100, 50);
        var section = rig.AddSection(300, 0, 400, 300);
        rig.Canvas.EditLabel(node);
        rig.Canvas.LabelEditCommitRequested += (_, _) => rig.Canvas.LabelEditEnded();

        rig.Canvas.EditLabel(section);

        Assert.Equal([node, section], rig.LabelEdits);
        Assert.Equal(1, rig.CommitRequestCount);
        Assert.Equal(section, rig.Canvas.EditingObjectId);
        Assert.Equal(section, rig.Canvas.GetOverlay().EditingObjectId);
        Assert.Empty(rig.Editor.SelectedIds);
    }

    [Fact]
    public void EditLabelClosesThePickerAndRejectsUnknownIds()
    {
        var rig = new CanvasTestRig();
        var a = rig.AddRect(0, 0, 100, 50);
        rig.Drag(100, 25, 300, 25);
        Assert.True(rig.Canvas.IsPickerOpen);

        rig.Canvas.EditLabel(a);

        Assert.False(rig.Canvas.IsPickerOpen);
        Assert.Equal(1, rig.PickerClosedCount);
        Assert.Throws<ArgumentException>(() => rig.Canvas.EditLabel("missing"));
    }
}
