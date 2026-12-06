using CGrapher.Core.Geometry;
using CGrapher.Core.Model;
using CGrapher.Core.Settings;
using CGrapher.Core.Snapping;
using static CGrapher.Core.Tests.TestDiagrams;

namespace CGrapher.Core.Tests;

public sealed class SnappingTests
{
    private static readonly HashSet<string> nothingExcluded = [];

    [Theory]
    [InlineData(14, 10)]
    [InlineData(15, 20)]
    [InlineData(-15, -10)]
    [InlineData(-16, -20)]
    [InlineData(0, 0)]
    public void GridSnapRoundsToTenWithHalvesUp(double value, double expected)
    {
        Assert.Equal(expected, SnapGrid.Snap(value));
    }

    [Fact]
    public void DisabledGridLeavesValuesAlone()
    {
        Assert.Equal(14.2, SnapGrid.Snap(14.2, false));
        Assert.Equal(new GeoPoint(10, 20), SnapGrid.Snap(new GeoPoint(12, 17), true));
    }

    [Fact]
    public void GuideSnapsTheClosestEdgeAndDrawsASegment()
    {
        var nodes = new[] { Rect("other", 104, 200, 100, 50) };

        var result = SnapGuides.Align(new GeoRect(0, 0, 100, 50), nodes, nothingExcluded, 1);

        Assert.Equal(4, result.OffsetX);
        Assert.Equal(0, result.OffsetY);
        var line = Assert.Single(result.Lines);
        AssertPoint(104, -12, line.Start);
        AssertPoint(104, 262, line.End);
    }

    [Fact]
    public void GuideAlignsVerticallyWithAHorizontalSegment()
    {
        var nodes = new[] { Rect("other", 300, 3, 100, 50) };

        var result = SnapGuides.Align(new GeoRect(0, 0, 100, 50), nodes, nothingExcluded, 1);

        Assert.Equal(0, result.OffsetX);
        Assert.Equal(3, result.OffsetY);
        var line = Assert.Single(result.Lines);
        AssertPoint(-12, 3, line.Start);
        AssertPoint(412, 3, line.End);
    }

    [Fact]
    public void GuideThresholdIsSixScreenPixels()
    {
        var nodes = new[] { Rect("other", 104, 200, 100, 50) };

        Assert.Equal(0, SnapGuides.Align(new GeoRect(0, 0, 100, 50), nodes, nothingExcluded, 2).OffsetX);
        Assert.Equal(4, SnapGuides.Align(new GeoRect(0, 0, 100, 50), nodes, nothingExcluded, 1).OffsetX);
        Assert.Equal(-7, SnapGuides.Align(new GeoRect(0, 0, 100, 50), [Rect("other", 93, 200, 100, 50)], nothingExcluded, .5).OffsetX);
    }

    [Fact]
    public void GuideIgnoresExcludedNodes()
    {
        var nodes = new[] { Rect("other", 104, 200, 100, 50) };

        var result = SnapGuides.Align(new GeoRect(0, 0, 100, 50), nodes, new HashSet<string>(["other"]), 1);

        Assert.Equal(0, result.OffsetX);
        Assert.Empty(result.Lines);
    }

    [Fact]
    public void MoveSnapsTheSelectionBoundsToTheGrid()
    {
        var editor = NewEditor();
        var node = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(80, 40));

        editor.BeginMove(node.Id, new GeoPoint(80, 40), false);
        editor.UpdateMove(new GeoPoint(93, 47), 1, false);
        editor.EndMove();

        AssertRect(10, 10, 160, 80, editor.Document.GetNode(node.Id).Bounds);
    }

    [Fact]
    public void AltBypassesGridAndGuides()
    {
        var editor = NewEditor();
        var node = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(80, 40));

        editor.BeginMove(node.Id, new GeoPoint(80, 40), false);
        var feedback = editor.UpdateMove(new GeoPoint(93, 47), 1, true);
        editor.EndMove();

        Assert.Empty(feedback.Guides);
        AssertRect(13, 7, 160, 80, editor.Document.GetNode(node.Id).Bounds);
    }

    [Fact]
    public void MoveAppliesSmartGuidesAfterTheGrid()
    {
        var settings = new EditorSettings
        {
            SnapToGrid = false,
        };

        var editor = NewEditor(settings);
        var anchor = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(80, 240));
        var moving = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(500, 40));

        editor.BeginMove(moving.Id, new GeoPoint(500, 40), false);
        var feedback = editor.UpdateMove(new GeoPoint(84, 40), 1, false);
        editor.EndMove();

        AssertRect(0, 0, 160, 80, editor.Document.GetNode(moving.Id).Bounds);
        var guide = Assert.Single(feedback.Guides);
        Assert.Equal(anchor.X, guide.Start.X);
    }

    [Fact]
    public void TinyDragBelowTheSlopDoesNotMove()
    {
        var editor = NewEditor();
        var node = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(80, 40));

        editor.BeginMove(node.Id, new GeoPoint(80, 40), false);
        var feedback = editor.UpdateMove(new GeoPoint(81, 41), 1, false);
        editor.EndMove();

        Assert.False(feedback.HasMoved);
        AssertRect(0, 0, 160, 80, editor.Document.GetNode(node.Id).Bounds);
    }
}
