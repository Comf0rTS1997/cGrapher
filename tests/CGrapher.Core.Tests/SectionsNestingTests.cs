using CGrapher.Core.Editing;
using CGrapher.Core.Geometry;
using CGrapher.Core.Model;
using CGrapher.Core.Sections;
using CGrapher.Core.Serialization;
using static CGrapher.Core.Tests.TestDiagrams;

namespace CGrapher.Core.Tests;

/// <summary>The editor never nests sections deeper than the reader accepts.</summary>
public sealed class SectionsNestingTests
{
    private const double ChainSize = 2000;
    private const double ChainInset = 10;
    private const double ChainCentre = ChainSize / 2;

    [Fact]
    public void WrapInSectionStopsAtTheNestingLimitAndTheFileStillLoads()
    {
        var editor = NewEditor();
        var shape = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(80, 40));

        Assert.Equal(SectionHierarchy.MaxDepth, WrapUntilRefused(editor));
        Assert.Equal(SectionHierarchy.MaxDepth, editor.Sections.DepthOf(editor.Document.GetNode(shape.Id)));
        var loaded = new DiagramFileSerializer().Deserialize(editor.Serialize());
        Assert.Equal(editor.Document.Nodes, loaded.Nodes);
    }

    [Fact]
    public void ANodeAtTheDeepestLevelMovesOnceWithItsSelectedOutermostSection()
    {
        var editor = NewEditor();
        var shape = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(80, 40));
        WrapUntilRefused(editor);
        var outermost = Assert.Single(editor.SelectedIds);
        editor.Select([outermost, shape.Id]);
        editor.Nudge(5, 0);

        Assert.Equal([outermost], editor.SelectionRoots.Select(node => node.Id));
        AssertPoint(shape.X + 5, shape.Y, editor.Document.GetNode(shape.Id).Bounds.TopLeft);
    }

    [Fact]
    public void AutoParentSkipsSectionsWithoutNestingRoom()
    {
        var document = SectionChain(SectionHierarchy.MaxDepth + 1);
        var deepest = Last(document);
        document.AddNode(Rect("shape", ChainCentre, ChainCentre, 20, 20));
        var sections = new SectionHierarchy(document);

        sections.AutoParent("shape");

        Assert.Equal(SectionHierarchy.MaxDepth, sections.DepthOf(deepest));
        Assert.Equal(deepest.ParentId, document.GetNode("shape").ParentId);
        Assert.Equal(SectionHierarchy.MaxDepth, sections.DepthOf(document.GetNode("shape")));
        new DiagramFileSerializer().Deserialize(new DiagramFileSerializer().Serialize(document));
    }

    [Fact]
    public void SectionForLeavesRoomForTheContentsOfASection()
    {
        var document = SectionChain(SectionHierarchy.MaxDepth);
        document.AddNode(Section("outer", ChainCentre, ChainCentre, 200, 200));
        document.AddNode(Section("inner", ChainCentre + 10, ChainCentre + 10, 100, 100).WithParent("outer"));
        document.AddNode(Rect("leaf", ChainCentre + 20, ChainCentre + 20, 20, 20).WithParent("inner"));
        var sections = new SectionHierarchy(document);

        var owner = sections.SectionFor(document.GetNode("outer"), new HashSet<string>(["inner", "leaf"]));

        Assert.Equal(2, sections.HeightOf([document.GetNode("outer")]));
        Assert.Equal(SectionHierarchy.MaxDepth - 3, sections.DepthOf(owner!));
    }

    [Fact]
    public void AdoptIntoLeavesSiblingsThatWouldNestTooDeep()
    {
        var document = SectionChain(SectionHierarchy.MaxDepth);
        var owner = Last(document);
        document.AddNode(Section("box", ChainCentre - 100, ChainCentre - 100, 300, 300).WithParent(owner.Id));
        document.AddNode(Rect("shape", ChainCentre, ChainCentre, 20, 20).WithParent(owner.Id));
        var sections = new SectionHierarchy(document);

        sections.AdoptInto("box");

        Assert.Equal(owner.Id, document.GetNode("box").ParentId);
        Assert.Equal(owner.Id, document.GetNode("shape").ParentId);
    }

    [Fact]
    public void SubtreesGroupEachRootWithItsContentsOnce()
    {
        var document = Document([Section("outer", 0, 0, 600, 600), Section("inner", 100, 100, 200, 200).WithParent("outer"), Rect("deep", 150, 150, 20, 20).WithParent("inner"), Rect("free", 900, 0, 20, 20)]);
        var sections = new SectionHierarchy(document);
        DiagramNode[] roots = [document.GetNode("outer"), document.GetNode("deep"), document.GetNode("free")];

        var subtrees = sections.Subtrees(roots);

        Assert.Equal([["outer", "inner", "deep"], ["free"]], subtrees.Select(subtree => subtree.Select(node => node.Id).ToArray()));
        Assert.Equal(["outer", "inner", "deep", "free"], sections.WithDescendants(roots).Select(node => node.Id));
        Assert.Equal(0, sections.HeightOf([document.GetNode("free")]));
    }

    private static int WrapUntilRefused(DiagramEditor editor)
    {
        var wraps = 0;
        while (editor.WrapInSection() is not null)
        {
            wraps++;
            Assert.True(wraps <= SectionHierarchy.MaxDepth, "Wrapping never stopped.");
        }

        return wraps;
    }

    /// <summary>Sections c0 to c(count - 1), each inset inside and parented to the previous one.</summary>
    private static DiagramDocument SectionChain(int count)
    {
        var nodes = new List<DiagramNode>();
        for (var i = 0; i < count; i++)
        {
            var inset = i * ChainInset;
            var section = Section($"c{i}", inset, inset, ChainSize - (2 * inset), ChainSize - (2 * inset));
            nodes.Add(i == 0 ? section : section.WithParent($"c{i - 1}"));
        }

        return Document(nodes);
    }

    private static DiagramNode Last(DiagramDocument document) => document.Nodes[^1];
}
