using CGrapher.Core.Geometry;
using CGrapher.Core.Interaction;
using CGrapher.Core.Model;
using CGrapher.Core.Routing;
using CGrapher.Core.Serialization;
using static CGrapher.Core.Tests.TestDiagrams;

namespace CGrapher.Core.Tests.Interaction;

/// <summary>Hover reuses wire geometry and section order until the content changes, then sees the new content.</summary>
public sealed class CanvasHoverCacheTests
{
    // A section the reviewer hovered: smaller than two corner radii, with rounding that put its inner corner box inside out.
    private const double TinyOrigin = 248.6685841570928;
    private const double TinySize = 2.213805145902468;
    private const int LongLabelLength = 60;

    [Fact]
    public void HoverFollowsAWireRerouteAfterItsNodeMoves()
    {
        var (rig, wire, b) = TwoConnectedNodes();
        rig.Move(250, 25);
        Assert.Equal(wire, rig.Canvas.GetOverlay().HoverWireId);

        rig.Editor.SetNodeGeometry(b, new GeoRect(300, 400, 100, 50));
        rig.Move(250, 25);
        Assert.Null(rig.Canvas.GetOverlay().HoverWireId);
        rig.Move(250, 425);

        Assert.Equal(wire, rig.Canvas.GetOverlay().HoverWireId);
    }

    [Fact]
    public void HoverForgetsDeletedWiresAndFindsThemAgainAfterUndo()
    {
        var (rig, wire, _) = TwoConnectedNodes();
        rig.Move(250, 25);

        rig.Editor.Select(wire);
        rig.Editor.DeleteSelection();
        rig.Move(250, 25);
        Assert.Null(rig.Canvas.GetOverlay().HoverWireId);
        rig.Editor.Undo();
        rig.Move(250, 25);

        Assert.Equal(wire, rig.Canvas.GetOverlay().HoverWireId);
    }

    [Fact]
    public void HoverSeesAReplacedDocument()
    {
        var (rig, _, _) = TwoConnectedNodes();
        rig.Move(250, 25);

        rig.Editor.NewDocument();
        rig.Move(250, 25);

        Assert.Null(rig.Canvas.GetOverlay().HoverWireId);
        Assert.Equal(CanvasCursor.Default, rig.Canvas.Cursor);
    }

    [Fact]
    public void SectionTitleHitsFollowTheSectionAfterItMoves()
    {
        var rig = new CanvasTestRig();
        var section = rig.AddSection(0, 0, 400, 300);
        rig.Move(20, 20);
        Assert.Equal(CanvasCursor.Move, rig.Canvas.Cursor);

        rig.Editor.SetNodeGeometry(section, new GeoRect(500, 500, 400, 300));
        rig.Move(20, 20);
        Assert.Equal(CanvasCursor.Default, rig.Canvas.Cursor);
        rig.Move(520, 520);

        Assert.Equal(CanvasCursor.Move, rig.Canvas.Cursor);
    }

    [Fact]
    public void HoverFindsTheFarEndOfALongLabelChip()
    {
        var rig = new CanvasTestRig();
        var a = rig.AddRect(0, 0, 100, 50);
        var b = rig.AddRect(0, 300, 100, 50);
        var wire = rig.AddWire(a, DiagramPortSide.South, b, DiagramPortSide.North);
        rig.Editor.SetLabel(wire, new string('x', LongLabelLength));
        var halfChip = ((LongLabelLength * CanvasTestLabels.CharWidth) + CanvasTestLabels.ChipPadding) / 2;
        Assert.True(halfChip > WireGeometry.LabelWidth / 2, "The chip must reach past the fixed label box.");

        rig.Move(50 + halfChip - 2, 175);

        Assert.Equal(wire, rig.Canvas.GetOverlay().HoverWireId);
        Assert.IsType<CanvasTestLabels>(rig.Editor.Spatial.LabelMeasurer);
    }

    [Fact]
    public void HoverFollowsTheChipHeightOfAWireWithItsOwnFontSize()
    {
        var rig = new CanvasTestRig();
        var a = rig.AddRect(0, 0, 100, 50);
        var b = rig.AddRect(0, 300, 100, 50);
        var wire = rig.AddWire(a, DiagramPortSide.South, b, DiagramPortSide.North);
        rig.Editor.SetLabel(wire, new string('x', 10));
        var anchor = rig.Editor.Spatial.FindWire(wire)!.Geometry.LabelAnchor;
        rig.Move(anchor.X + 35, anchor.Y + 15.5);
        Assert.Null(rig.Canvas.GetOverlay().HoverWireId);

        rig.Editor.Select(wire);
        rig.Editor.SetFontSize(24);
        rig.Editor.ClearSelection();
        rig.Move(anchor.X + 35, anchor.Y + 15);

        Assert.Equal(wire, rig.Canvas.GetOverlay().HoverWireId);
    }

    [Fact]
    public void DisposingTheCanvasHandsTheIndexBackItsFixedLabelBox()
    {
        var rig = new CanvasTestRig();

        rig.Canvas.Dispose();

        Assert.IsType<WireLabelFixedMeasurer>(rig.Editor.Spatial.LabelMeasurer);
    }

    [Fact]
    public void HoveringAShapeInASectionSmallerThanItsCornersDoesNotThrow()
    {
        var rig = new CanvasTestRig();
        var document = Document([Section("s1", TinyOrigin, TinyOrigin, TinySize, TinySize), Rect("n1", TinyOrigin, TinyOrigin, 1, 1) with { ParentId = "s1" }]);
        rig.Editor.Load(new DiagramFileSerializer().Serialize(document));

        rig.Move(TinyOrigin + .5, TinyOrigin + .5);

        // The shape is so small that the pointer over it is also on one of its ports.
        Assert.Equal(CanvasCursor.Crosshair, rig.Canvas.Cursor);
        Assert.Contains(rig.Canvas.GetOverlay().Ports, port => port.IsHot);
    }

    private static (CanvasTestRig Rig, string Wire, string B) TwoConnectedNodes()
    {
        var rig = new CanvasTestRig();
        var a = rig.AddRect(0, 0, 100, 50);
        var b = rig.AddRect(300, 0, 100, 50);
        return (rig, rig.AddWire(a, DiagramPortSide.East, b, DiagramPortSide.West), b);
    }
}
