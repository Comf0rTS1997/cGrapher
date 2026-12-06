using CGrapher.Core.Geometry;
using CGrapher.Core.Model;
using static CGrapher.Core.Tests.TestDiagrams;

namespace CGrapher.Core.Tests;

/// <summary>Section queries cache the hierarchy per document version, yet always answer from the current content.</summary>
public sealed class SectionsCacheTests
{
    [Fact]
    public void DescendantsFollowNodesLeavingAndJoiningASection()
    {
        var editor = NewEditor();
        var section = editor.AddNode(DiagramNodeKind.Section, new GeoPoint(200, 150)).Id;
        editor.SetNodeGeometry(section, new GeoRect(0, 0, 400, 300));
        var shape = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(200, 150)).Id;
        Assert.Equal([shape], editor.Sections.Descendants(section).Select(node => node.Id));

        editor.SetNodeGeometry(shape, new GeoRect(1000, 1000, 100, 50));
        Assert.Empty(editor.Sections.Descendants(section));

        editor.Undo();
        Assert.Equal([shape], editor.Sections.Descendants(section).Select(node => node.Id));
    }

    [Fact]
    public void QueriesReturnCurrentRecordsAfterMoves()
    {
        var editor = NewEditor();
        var section = editor.AddNode(DiagramNodeKind.Section, new GeoPoint(200, 150)).Id;
        var shape = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(200, 150)).Id;
        _ = editor.Sections.SectionsByDepth();
        _ = editor.Sections.Descendants(section);

        editor.SetNodeGeometry(section, editor.Document.GetNode(section).Bounds.Offset(500, 0));

        Assert.Equal(editor.Document.GetNode(section), Assert.Single(editor.Sections.SectionsByDepth()));
        Assert.Equal(editor.Document.GetNode(shape), Assert.Single(editor.Sections.Descendants(section)));
    }

    [Fact]
    public void DropTargetsFollowAMovedSection()
    {
        var editor = NewEditor();
        var section = editor.AddNode(DiagramNodeKind.Section, new GeoPoint(200, 150)).Id;
        editor.SetNodeGeometry(section, new GeoRect(0, 0, 400, 300));
        var shape = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(1200, 150)).Id;
        Assert.Null(editor.Sections.SectionFor(editor.Document.GetNode(shape), new HashSet<string>()));

        editor.SetNodeGeometry(section, new GeoRect(1000, 0, 400, 300));

        Assert.Equal(section, editor.Sections.SectionFor(editor.Document.GetNode(shape), new HashSet<string>())?.Id);
        Assert.Equal(section, editor.Document.GetNode(shape).ParentId);
    }

    [Fact]
    public void RestoringTheSameNodesKeepsTheNodeOrderVersion()
    {
        var editor = NewEditor();
        var a = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(0, 0)).Id;
        editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(300, 0));
        var order = editor.Document.NodeOrderVersion;

        editor.SetNodeGeometry(a, new GeoRect(50, 50, 100, 50));
        editor.Undo();
        editor.Redo();
        Assert.Equal(order, editor.Document.NodeOrderVersion);

        editor.Select(a);
        editor.DeleteSelection();
        Assert.NotEqual(order, editor.Document.NodeOrderVersion);
    }

    [Fact]
    public void ReparentingOrMovingShapesKeepsTheSectionVersion()
    {
        var editor = NewEditor();
        var section = editor.AddNode(DiagramNodeKind.Section, new GeoPoint(200, 150)).Id;
        editor.SetNodeGeometry(section, new GeoRect(0, 0, 800, 300));
        var shapes = new[] { editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(1000, 150)).Id, editor.AddNode(DiagramNodeKind.Ellipse, new GeoPoint(1300, 150)).Id };
        var version = editor.Document.SectionVersion;

        editor.Select(shapes);
        editor.BeginMove(shapes[0], new GeoPoint(1000, 150), false);
        editor.UpdateMove(new GeoPoint(100, 150), 1, true);
        editor.EndMove();

        Assert.All(shapes, id => Assert.Equal(section, editor.Document.GetNode(id).ParentId));
        Assert.Equal(version, editor.Document.SectionVersion);
    }

    [Fact]
    public void ChangingASectionAdvancesTheSectionVersion()
    {
        var editor = NewEditor();
        var section = editor.AddNode(DiagramNodeKind.Section, new GeoPoint(200, 150)).Id;
        var version = editor.Document.SectionVersion;

        editor.SetLabel(section, "Renamed");
        var renamed = editor.Document.SectionVersion;
        editor.SetNodeGeometry(section, new GeoRect(500, 0, 400, 300));

        Assert.NotEqual(version, renamed);
        Assert.NotEqual(renamed, editor.Document.SectionVersion);
    }
}
