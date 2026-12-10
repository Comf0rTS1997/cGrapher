using CGrapher.Core.Camera;
using CGrapher.Core.Editing;
using CGrapher.Core.Geometry;
using CGrapher.Core.Model;
using CGrapher.Core.Sections;
using CGrapher.Core.Settings;
using static CGrapher.Core.Tests.TestDiagrams;

namespace CGrapher.Core.Tests;

public sealed class SectionsTests
{
    [Fact]
    public void ShapeDroppedInsideASectionJoinsIt()
    {
        var editor = NewEditor();
        var section = editor.AddNode(DiagramNodeKind.Section, new GeoPoint(240, 160));
        var shape = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(100, 100));

        AssertRect(0, 0, 480, 320, section.Bounds);
        Assert.Equal(section.Id, shape.ParentId);
    }

    [Fact]
    public void ShapeDraggedOutLeavesAndDraggedBackInRejoins()
    {
        var editor = NewEditor();
        var section = editor.AddNode(DiagramNodeKind.Section, new GeoPoint(240, 160));
        var shape = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(100, 100));

        Drag(editor, shape.Id, new GeoPoint(100, 100), new GeoPoint(900, 100));
        Assert.Null(editor.Document.GetNode(shape.Id).ParentId);

        Drag(editor, shape.Id, new GeoPoint(900, 100), new GeoPoint(100, 100));
        Assert.Equal(section.Id, editor.Document.GetNode(shape.Id).ParentId);
    }

    [Fact]
    public void MovingASectionCarriesItsContents()
    {
        var editor = NewEditor();
        var section = editor.AddNode(DiagramNodeKind.Section, new GeoPoint(240, 160));
        var shape = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(100, 100));

        Drag(editor, section.Id, new GeoPoint(10, 10), new GeoPoint(210, 110));

        AssertRect(200, 100, 480, 320, editor.Document.GetNode(section.Id).Bounds);
        AssertRect(220, 160, 160, 80, editor.Document.GetNode(shape.Id).Bounds);
        Assert.Equal(section.Id, editor.Document.GetNode(shape.Id).ParentId);
    }

    [Fact]
    public void DropTargetIsReportedWhileDragging()
    {
        var editor = NewEditor();
        var section = editor.AddNode(DiagramNodeKind.Section, new GeoPoint(240, 160));
        var shape = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(800, 100));

        editor.BeginMove(shape.Id, new GeoPoint(800, 100), false);
        var feedback = editor.UpdateMove(new GeoPoint(100, 100), 1, true);
        editor.CancelMove();

        Assert.Equal(section.Id, feedback.DropTargetId);
        Assert.Null(editor.Document.GetNode(shape.Id).ParentId);
        AssertRect(720, 60, 160, 80, editor.Document.GetNode(shape.Id).Bounds);
    }

    [Fact]
    public void DrawingASectionAroundShapesAdoptsThem()
    {
        var editor = NewEditor();
        var inside = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(100, 100));
        var outside = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(900, 100));

        editor.BeginDraw(DiagramNodeKind.Section, new GeoPoint(0, 0));
        editor.UpdateDraw(new GeoPoint(400, 300), false, false);
        var section = editor.EndDraw(1);

        Assert.Equal(section.Id, editor.Document.GetNode(inside.Id).ParentId);
        Assert.Null(editor.Document.GetNode(outside.Id).ParentId);
    }

    [Fact]
    public void ShrinkingASectionReleasesShapesThatNoLongerFit()
    {
        var editor = NewEditor();
        var section = editor.AddNode(DiagramNodeKind.Section, new GeoPoint(240, 160));
        var shape = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(400, 250));

        editor.BeginResize(section.Id, GeoCorner.SouthEast, new GeoPoint(480, 320));
        editor.UpdateResize(new GeoPoint(200, 200), false, false);
        editor.EndResize();

        AssertRect(0, 0, 200, 200, editor.Document.GetNode(section.Id).Bounds);
        Assert.Null(editor.Document.GetNode(shape.Id).ParentId);
    }

    [Fact]
    public void DraggingASectionSideAdoptsAndReleasesShapes()
    {
        var editor = NewEditor();
        var section = editor.AddNode(DiagramNodeKind.Section, new GeoPoint(240, 160));
        var inside = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(400, 160));
        var outside = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(700, 160));
        Assert.Null(editor.Document.GetNode(outside.Id).ParentId);

        editor.BeginResize(section.Id, GeoSides.East, new GeoPoint(480, 160));
        editor.UpdateResize(new GeoPoint(800, 160), false, false);
        editor.EndResize();
        Assert.Equal(section.Id, editor.Document.GetNode(outside.Id).ParentId);
        editor.BeginResize(section.Id, GeoSides.East, new GeoPoint(800, 160));
        editor.UpdateResize(new GeoPoint(300, 160), false, false);
        editor.EndResize();

        AssertRect(0, 0, 300, 320, editor.Document.GetNode(section.Id).Bounds);
        Assert.Null(editor.Document.GetNode(inside.Id).ParentId);
        Assert.Null(editor.Document.GetNode(outside.Id).ParentId);
    }

    [Fact]
    public void NestedSectionJoinsTheOuterSectionOnlyWhenFullyInsideAndSmaller()
    {
        var document = Document([Section("outer", 0, 0, 600, 600), Section("inner", 100, 100, 200, 200), Section("same", 0, 0, 600, 600)]);
        var sections = new SectionHierarchy(document);

        sections.ReparentAll();

        Assert.Equal("outer", document.GetNode("inner").ParentId);
        Assert.Null(document.GetNode("outer").ParentId);
        Assert.Null(document.GetNode("same").ParentId);
    }

    [Fact]
    public void ShapesJoinTheInnermostSectionByCentre()
    {
        var document = Document([Section("outer", 0, 0, 600, 600), Section("inner", 100, 100, 200, 200), Rect("shape", 150, 150, 300, 20)]);
        var sections = new SectionHierarchy(document);

        sections.ReparentAll();

        Assert.Equal("inner", document.GetNode("shape").ParentId);
        Assert.Equal(1, sections.DepthOf(document.GetNode("inner")));
        Assert.Equal(2, sections.DepthOf(document.GetNode("shape")));
        Assert.Equal(["outer", "inner"], sections.SectionsByDepth().Select(node => node.Id));
        Assert.Equal(["inner", "shape"], sections.Descendants("outer").Select(node => node.Id));
    }

    [Fact]
    public void AutoParentNeverChoosesADescendant()
    {
        var document = Document([Section("big", 0, 0, 500, 500), Section("small", 100, 100, 100, 100).WithParent("big")]);
        var sections = new SectionHierarchy(document);
        document.ReplaceNode(document.GetNode("big").WithBounds(new GeoRect(110, 110, 50, 50)));

        sections.AutoParent("big");

        Assert.Null(document.GetNode("big").ParentId);
    }

    [Fact]
    public void HierarchyWalksAreCycleSafe()
    {
        var document = Document([Section("a", 0, 0, 100, 100).WithParent("b"), Section("b", 0, 0, 100, 100).WithParent("a")]);
        var sections = new SectionHierarchy(document);

        Assert.Equal(["b"], sections.Descendants("a").Select(node => node.Id));
        Assert.Equal(SectionHierarchy.MaxDepth, sections.DepthOf(document.GetNode("a")));
        Assert.Equal(2, sections.SectionsByDepth().Count);
        Assert.Empty(sections.SelectionRoots(new HashSet<string>(["a", "b"])));
        Assert.Equal(2, sections.WithDescendants([document.GetNode("a")]).Count);
    }

    [Fact]
    public void SelectionRootsSkipNodesWhoseAncestorIsSelected()
    {
        var document = Document([Section("outer", 0, 0, 600, 600), Section("inner", 100, 100, 200, 200).WithParent("outer"), Rect("deep", 150, 150, 20, 20).WithParent("inner"), Rect("free", 900, 0, 20, 20)]);
        var sections = new SectionHierarchy(document);

        var roots = sections.SelectionRoots(new HashSet<string>(["outer", "deep", "free"]));

        Assert.Equal(["outer", "free"], roots.Select(node => node.Id));
    }

    [Fact]
    public void DeletingASectionDeletesItsContentsAndTheirWires()
    {
        var editor = NewEditor();
        var section = editor.AddNode(DiagramNodeKind.Section, new GeoPoint(240, 160));
        var inside = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(100, 100));
        var outside = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(900, 100));
        editor.AddWire(Attached(inside.Id), Attached(outside.Id));
        var survivor = editor.AddWire(Attached(outside.Id), Loose(1200, 0));

        editor.Select(section.Id);
        editor.DeleteSelection();

        Assert.Equal([outside.Id], editor.Document.Nodes.Select(node => node.Id));
        Assert.Equal([survivor.Id], editor.Document.Wires.Select(wire => wire.Id));
        Assert.Empty(editor.SelectedIds);
    }

    [Fact]
    public void WrapInSectionPadsTheContentAndKeepsTheCommonParent()
    {
        var editor = NewEditor();
        var outer = editor.AddNode(DiagramNodeKind.Section, new GeoPoint(500, 500));
        var a = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(400, 400));
        var b = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(600, 500));

        editor.Select([a.Id, b.Id]);
        var section = editor.WrapInSection()!;

        AssertRect(280, 300, 440, 280, section.Bounds);
        Assert.Equal(outer.Id, section.ParentId);
        Assert.Equal("Section 2", section.Label);
        Assert.Equal(section.Id, editor.Document.GetNode(a.Id).ParentId);
        Assert.Equal(section.Id, editor.Document.GetNode(b.Id).ParentId);
        Assert.Equal([section.Id], editor.SelectedIds);
    }

    [Fact]
    public void RemoveSectionKeepsContentsAndHandsThemToTheOuterSection()
    {
        var editor = NewEditor();
        var outer = editor.AddNode(DiagramNodeKind.Section, new GeoPoint(500, 500));
        var a = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(400, 400));
        editor.Select(a.Id);
        var inner = editor.WrapInSection()!;

        editor.RemoveSections();

        Assert.Null(editor.Document.FindNode(inner.Id));
        Assert.Equal(outer.Id, editor.Document.GetNode(a.Id).ParentId);
        Assert.Empty(editor.SelectedIds);
    }

    [Fact]
    public void SectionTitleHidesOnNarrowSectionsAndCapsItsWidth()
    {
        var camera = new CameraState();
        camera.Set(2, new GeoPoint(10, 20));

        var metrics = DiagramTextMetrics.Default;

        AssertRect(18, 28, 280, 24, SectionTitleLayout.ScreenBounds(Section("s", 0, 0, 480, 320), camera, metrics)!.Value);
        AssertRect(18, 28, 64, 24, SectionTitleLayout.ScreenBounds(Section("s", 0, 0, 40, 320), camera, metrics)!.Value);
        Assert.Null(SectionTitleLayout.ScreenBounds(Section("s", 0, 0, 35, 320), camera, metrics));
    }

    [Fact]
    public void SectionTitleBoxScalesWithTheDefaultFontSize()
    {
        var camera = new CameraState();
        camera.Set(2, new GeoPoint(10, 20));
        var doubled = new DiagramTextMetrics(DiagramTextMetrics.DefaultFontFamily, 2 * DiagramTextMetrics.DefaultFontSize);

        Assert.Equal(2, SectionTitleLayout.Scale(doubled));
        AssertRect(18, 28, 560, 48, SectionTitleLayout.ScreenBounds(Section("s", 0, 0, 480, 320), camera, doubled)!.Value);
        AssertRect(18, 28, 64, 48, SectionTitleLayout.ScreenBounds(Section("s", 0, 0, 40, 320), camera, doubled)!.Value);
    }

    [Fact]
    public void WrapHeaderGrowsWithTheTitleBoxSoTheGapUnderTheTitleStays()
    {
        var doubled = new DiagramTextMetrics(DiagramTextMetrics.DefaultFontFamily, 2 * DiagramTextMetrics.DefaultFontSize);

        Assert.Equal(SectionMetrics.WrapHeader, SectionMetrics.WrapHeaderFor(DiagramTextMetrics.Default));
        Assert.Equal(80, SectionMetrics.WrapHeaderFor(doubled));
    }

    [Fact]
    public void WrapInSectionLeavesRoomForALargerTitle()
    {
        var editor = NewEditor(new EditorSettings { DefaultFontSize = 2 * DiagramTextMetrics.DefaultFontSize });
        var a = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(400, 400));
        var b = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(600, 500));

        editor.Select([a.Id, b.Id]);
        var section = editor.WrapInSection()!;

        AssertRect(280, 280, 440, 300, section.Bounds);
    }

    private static void Drag(DiagramEditor editor, string nodeId, GeoPoint from, GeoPoint to)
    {
        editor.BeginMove(nodeId, from, false);
        editor.UpdateMove(to, 1, false);
        editor.EndMove();
    }
}
