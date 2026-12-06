using CGrapher.Core.Editing;
using CGrapher.Core.Geometry;
using CGrapher.Core.Model;
using static CGrapher.Core.Tests.TestDiagrams;

namespace CGrapher.Core.Tests;

public sealed class EditorArrangeTests
{
    [Theory]
    [InlineData(DiagramEditorAlignMode.Left, 0, 0, 0, 200)]
    [InlineData(DiagramEditorAlignMode.HorizontalCenter, 310, 0, 150, 200)]
    [InlineData(DiagramEditorAlignMode.Right, 620, 0, 300, 200)]
    [InlineData(DiagramEditorAlignMode.Top, 0, 0, 300, 0)]
    [InlineData(DiagramEditorAlignMode.VerticalMiddle, 0, 220, 300, 100)]
    [InlineData(DiagramEditorAlignMode.Bottom, 0, 440, 300, 200)]
    public void AlignMovesRootsAndCarriesSectionContents(DiagramEditorAlignMode mode, double shapeX, double shapeY, double sectionX, double sectionY)
    {
        var editor = NewEditor();
        var shape = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(80, 40));
        var section = editor.AddNode(DiagramNodeKind.Section, new GeoPoint(540, 360));
        var child = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(400, 300));
        editor.Select([shape.Id, section.Id, child.Id]);

        editor.Align(mode);

        AssertPoint(shapeX, shapeY, editor.Document.GetNode(shape.Id).Bounds.TopLeft);
        AssertPoint(sectionX, sectionY, editor.Document.GetNode(section.Id).Bounds.TopLeft);
        AssertPoint(sectionX + 20, sectionY + 60, editor.Document.GetNode(child.Id).Bounds.TopLeft);
        Assert.Equal(section.Id, editor.Document.GetNode(child.Id).ParentId);
        Assert.Null(editor.Document.GetNode(shape.Id).ParentId);
    }

    [Fact]
    public void AlignNeedsTwoRoots()
    {
        var editor = NewEditor();
        var section = editor.AddNode(DiagramNodeKind.Section, new GeoPoint(540, 360));
        var child = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(400, 300));
        editor.Select([section.Id, child.Id]);
        var before = editor.Document.Nodes.ToArray();

        editor.Align(DiagramEditorAlignMode.Left);

        Assert.Equal(before, editor.Document.Nodes);
    }

    [Fact]
    public void NudgeBurstBecomesOneUndoStepAndUpdatesMembership()
    {
        var editor = NewEditor();
        var section = editor.AddNode(DiagramNodeKind.Section, new GeoPoint(540, 360));
        var shape = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(250, 250));
        editor.MarkSaved();

        for (var i = 0; i < 6; i++)
        {
            editor.Nudge(DiagramEditor.NudgeLargeStep, 0);
        }

        editor.Nudge(0, DiagramEditor.NudgeStep);
        Assert.True(editor.IsDirty);
        Assert.Null(editor.Document.GetNode(shape.Id).ParentId);
        editor.CompleteNudge();

        AssertPoint(230, 211, editor.Document.GetNode(shape.Id).Bounds.TopLeft);
        Assert.Equal(section.Id, editor.Document.GetNode(shape.Id).ParentId);
        editor.Undo();
        Assert.Equal(shape, editor.Document.GetNode(shape.Id));
        Assert.False(editor.IsDirty);
    }

    [Fact]
    public void UndoDuringANudgeBurstUndoesJustTheNudge()
    {
        var editor = NewEditor();
        var shape = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(80, 40));

        editor.Nudge(5, 0);
        editor.Undo();

        Assert.Equal(shape, editor.Document.GetNode(shape.Id));
        Assert.True(editor.CanRedo);
    }

    [Fact]
    public void NudgeCarriesSectionContents()
    {
        var editor = NewEditor();
        var section = editor.AddNode(DiagramNodeKind.Section, new GeoPoint(240, 160));
        var child = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(100, 100));
        editor.Select(section.Id);

        editor.Nudge(-1, 0);
        editor.CompleteNudge();

        AssertPoint(19, 60, editor.Document.GetNode(child.Id).Bounds.TopLeft);
    }

    [Fact]
    public void NudgeAndAlignMoveEveryNodeOnceAcrossManySectionRoots()
    {
        const int sectionCount = 40;
        const double spacing = 600;
        var editor = NewEditor();
        var pairs = Enumerable.Range(0, sectionCount)
            .Select(i => (Section: editor.AddNode(DiagramNodeKind.Section, new GeoPoint(i * spacing, i * 7)), Child: editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(i * spacing, i * 7))))
            .ToArray();
        editor.SelectAll();

        editor.Nudge(3, -2);
        editor.CompleteNudge();
        foreach (var (section, child) in pairs)
        {
            AssertPoint(section.X + 3, section.Y - 2, editor.Document.GetNode(section.Id).Bounds.TopLeft);
            AssertPoint(child.X + 3, child.Y - 2, editor.Document.GetNode(child.Id).Bounds.TopLeft);
        }

        editor.Align(DiagramEditorAlignMode.Top);
        var top = pairs.Min(pair => pair.Section.Y) - 2;
        foreach (var (section, child) in pairs)
        {
            Assert.Equal(top, editor.Document.GetNode(section.Id).Y);
            Assert.Equal(top + child.Y - section.Y, editor.Document.GetNode(child.Id).Y);
            Assert.Equal(section.Id, editor.Document.GetNode(child.Id).ParentId);
        }
    }

    [Fact]
    public void BringToFrontAndSendToBackReorderZ()
    {
        var editor = NewEditor();
        var a = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(0, 0));
        var b = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(10, 10));
        var c = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(20, 20));

        editor.Select(b.Id);
        editor.BringToFront();
        Assert.Equal([a.Id, c.Id, b.Id], editor.Document.Nodes.Select(node => node.Id));

        editor.Select([c.Id, b.Id]);
        editor.SendToBack();
        Assert.Equal([c.Id, b.Id, a.Id], editor.Document.Nodes.Select(node => node.Id));

        editor.Undo();
        Assert.Equal([a.Id, c.Id, b.Id], editor.Document.Nodes.Select(node => node.Id));
    }
}
