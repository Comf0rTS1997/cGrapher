using CGrapher.Core.Editing;
using CGrapher.Core.Geometry;
using CGrapher.Core.Model;
using CGrapher.Core.Palette;
using CGrapher.Core.Settings;
using static CGrapher.Core.Tests.TestDiagrams;

namespace CGrapher.Core.Tests;

public sealed class EditorWireTests
{
    [Fact]
    public void PickedShapeIsAnchoredByItsFacingPortAtTheDropPoint()
    {
        var editor = NewEditor();
        var source = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(80, 40));

        var created = editor.AddWireWithNewNode(Attached(source.Id, DiagramPortSide.East), new GeoPoint(300, 40), DiagramNodeKind.Rectangle);

        AssertRect(300, 0, 160, 80, created.Bounds);
        Assert.Equal(source.Color, created.Color);
        Assert.Equal([created.Id], editor.SelectedIds);
        var wire = Assert.Single(editor.Document.Wires);
        Assert.Equal(Attached(source.Id, DiagramPortSide.East), wire.From);
        Assert.Equal(Attached(created.Id), wire.To);
    }

    [Fact]
    public void PickedShapeUsesTheAutomaticSideTowardTheDrop()
    {
        var editor = NewEditor();
        var source = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(80, 40));

        var created = editor.AddWireWithNewNode(Attached(source.Id), new GeoPoint(80, 300), DiagramNodeKind.Ellipse);

        AssertRect(10, 300, 150, 90, created.Bounds);
        AssertPoint(85, 300, ShapePorts.Position(created, DiagramPortSide.North));
    }

    [Fact]
    public void PickedShapeColourFollowsTheDesignRules()
    {
        var editor = NewEditor();
        var shape = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(80, 40));
        editor.SetColor(DiagramColor.FromKey(PaletteKey.Orange));
        var text = editor.AddNode(DiagramNodeKind.Text, new GeoPoint(80, 600));
        editor.Select(shape.Id);
        editor.SetColor(DiagramColor.FromKey(PaletteKey.Purple));
        editor.Select(text.Id);

        var fromText = editor.AddWireWithNewNode(Attached(text.Id), new GeoPoint(600, 600), DiagramNodeKind.Hexagon);
        var textFromShape = editor.AddWireWithNewNode(Attached(shape.Id), new GeoPoint(600, 40), DiagramNodeKind.Text);

        Assert.Equal(DiagramColor.Gray, text.Color);
        Assert.Equal(DiagramColor.FromKey(PaletteKey.Purple), fromText.Color);
        Assert.Equal(DiagramColor.Gray, textFromShape.Color);
        Assert.True(textFromShape.TextStyle.Bold);
    }

    [Fact]
    public void PickedNodeJoinsTheSectionItLandsIn()
    {
        var editor = NewEditor();
        var section = editor.AddNode(DiagramNodeKind.Section, new GeoPoint(840, 160));
        var source = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(80, 40));

        var created = editor.AddWireWithNewNode(Attached(source.Id), new GeoPoint(700, 40), DiagramNodeKind.Rectangle);

        Assert.Equal(section.Id, created.ParentId);
        Assert.Throws<ArgumentException>(() => editor.AddWireWithNewNode(Attached(source.Id), new GeoPoint(0, 900), DiagramNodeKind.Section));
    }

    [Fact]
    public void NoShapeKeepsALooseEndAndSelectsTheWire()
    {
        var settings = new EditorSettings
        {
            DefaultWireRouting = DiagramRouting.Straight,
        };

        var editor = NewEditor(settings);
        var source = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(80, 40));

        var wire = editor.AddWireWithLooseEnd(Attached(source.Id), new GeoPoint(500, 500));

        Assert.Equal(Loose(500, 500), wire.To);
        Assert.Equal(DiagramRouting.Straight, wire.Routing);
        Assert.Equal((DiagramColor.Gray, 2d, true, false), (wire.Color, wire.Width, wire.ArrowEnd, wire.ArrowStart));
        Assert.Equal([wire.Id], editor.SelectedIds);
    }

    [Fact]
    public void LinkPreviewSnapsToTheNearestPortOfAnotherNode()
    {
        var editor = NewEditor();
        var a = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(80, 40));
        var b = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(480, 40));

        var preview = editor.PreviewLink(Attached(a.Id, DiagramPortSide.East), new GeoPoint(395, 45), 1, DiagramRouting.Elbow, false);

        Assert.Equal(b.Id, preview.TargetNodeId);
        Assert.Equal(DiagramPortSide.West, preview.TargetSide);
        Assert.Equal(Attached(b.Id, DiagramPortSide.West), preview.ProposedEnd);
        AssertPoint(160, 40, preview.Geometry.Terminals.Start);
        AssertPoint(400, 40, preview.Geometry.Terminals.End);
        Assert.Empty(preview.Geometry.ArrowHeads);
    }

    [Fact]
    public void LinkPreviewOverEmptyCanvasOrTheSourceStaysLoose()
    {
        var editor = NewEditor();
        var a = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(80, 40));

        var overSource = editor.PreviewLink(Attached(a.Id), new GeoPoint(80, 40), 1, DiagramRouting.Curved, false);
        var empty = editor.PreviewLink(Attached(a.Id), new GeoPoint(900, 900), 1, DiagramRouting.Curved, false);

        Assert.Null(overSource.TargetNodeId);
        Assert.Equal(Loose(900, 900), empty.ProposedEnd);
        Assert.Null(empty.TargetSide);
    }

    [Fact]
    public void LinkPreviewSnapsLooseEndsToTheGridUnlessBypassedOrSnappingIsOff()
    {
        var settings = new EditorSettings();
        var editor = NewEditor(settings);
        var start = Loose(0, 0);

        var snapped = editor.PreviewLink(start, new GeoPoint(203, 96), 1, DiagramRouting.Straight, false);
        var bypassed = editor.PreviewLink(start, new GeoPoint(203, 96), 1, DiagramRouting.Straight, true);
        settings.SnapToGrid = false;
        var unsnapped = editor.PreviewLink(start, new GeoPoint(203, 96), 1, DiagramRouting.Straight, false);

        Assert.Equal(Loose(200, 100), snapped.ProposedEnd);
        AssertPoint(200, 100, snapped.Geometry.Terminals.End);
        Assert.Equal(Loose(203, 96), bypassed.ProposedEnd);
        Assert.Equal(Loose(203, 96), unsnapped.ProposedEnd);
    }

    [Fact]
    public void LinkPreviewFromALooseStartAttachesToANodeOrStaysLoose()
    {
        var editor = NewEditor();
        var b = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(480, 40));

        var attached = editor.PreviewLink(Loose(100, 300), new GeoPoint(398, 42), 1, DiagramRouting.Elbow, false);
        var loose = editor.PreviewLink(Loose(100, 300), new GeoPoint(900, 900), 1, DiagramRouting.Elbow, false);

        Assert.Equal(Attached(b.Id, DiagramPortSide.West), attached.ProposedEnd);
        AssertPoint(100, 300, attached.Geometry.Terminals.Start);
        AssertPoint(400, 40, attached.Geometry.Terminals.End);
        Assert.Equal(Loose(900, 900), loose.ProposedEnd);
    }

    [Fact]
    public void ReconnectMovesOneEndAndRejectsSections()
    {
        var editor = NewEditor();
        var a = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(80, 40));
        var b = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(480, 40));
        var section = editor.AddNode(DiagramNodeKind.Section, new GeoPoint(2000, 2000));
        var wire = editor.AddWire(Attached(a.Id), Attached(b.Id));

        editor.ReconnectWireEnd(wire.Id, DiagramWireEndRole.To, Loose(1000, 1000));
        editor.ReconnectWireEnd(wire.Id, DiagramWireEndRole.From, Attached(b.Id, DiagramPortSide.South));

        var updated = editor.Document.GetWire(wire.Id);
        Assert.Equal(Attached(b.Id, DiagramPortSide.South), updated.From);
        Assert.Equal(Loose(1000, 1000), updated.To);
        Assert.Throws<ArgumentException>(() => editor.ReconnectWireEnd(wire.Id, DiagramWireEndRole.To, Attached(section.Id)));
    }

    [Theory]
    [InlineData(7.3, 6)]
    [InlineData(2.3, 2.5)]
    [InlineData(2.2, 2)]
    [InlineData(.2, 1)]
    public void WireWidthSnapsToHalfStepsWithinOneToSix(double requested, double expected)
    {
        var editor = NewEditor();
        var a = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(80, 40));
        var wire = editor.AddWireWithLooseEnd(Attached(a.Id), new GeoPoint(500, 0));

        editor.SetWireWidth(requested);

        Assert.Equal(expected, editor.Document.GetWire(wire.Id).Width);
    }

    [Fact]
    public void WireStyleOperationsApplyToSelectedWiresOnly()
    {
        var editor = NewEditor();
        var a = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(80, 40));
        var b = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(480, 40));
        var untouched = editor.AddWire(Attached(a.Id), Attached(b.Id));
        var wire = editor.AddWire(Attached(a.Id, DiagramPortSide.North), Loose(0, -300));

        editor.SetWireRouting(DiagramRouting.Curved);
        editor.SetWireDashed(true);
        editor.SetArrowStart(true);
        editor.SetArrowEnd(false);
        editor.ReverseWires();

        var updated = editor.Document.GetWire(wire.Id);
        Assert.Equal((DiagramRouting.Curved, true, true, false), (updated.Routing, updated.Dashed, updated.ArrowStart, updated.ArrowEnd));
        Assert.Equal(Loose(0, -300), updated.From);
        Assert.Equal(Attached(a.Id, DiagramPortSide.North), updated.To);
        Assert.Equal(untouched, editor.Document.GetWire(untouched.Id));
    }

    [Fact]
    public void WireOperationsAreUndoable()
    {
        var editor = NewEditor();
        var a = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(80, 40));
        var wire = editor.AddWireWithLooseEnd(Attached(a.Id), new GeoPoint(500, 0));

        editor.SetWireDashed(true);
        editor.Undo();

        Assert.False(editor.Document.GetWire(wire.Id).Dashed);
        editor.Undo();
        Assert.Empty(editor.Document.Wires);
    }
}
