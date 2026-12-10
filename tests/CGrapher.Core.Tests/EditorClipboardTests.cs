using CGrapher.Core.Editing;
using CGrapher.Core.Geometry;
using CGrapher.Core.Model;
using static CGrapher.Core.Tests.TestDiagrams;

namespace CGrapher.Core.Tests;

public sealed class EditorClipboardTests
{
    [Fact]
    public void PasteRemapsIdsParentsAndWireEndsAndOffsetsCumulatively()
    {
        var editor = NewEditor();
        var (section, a, b, inner, loose) = BuildSectionWithWires(editor);
        editor.Select(section.Id);
        editor.Copy();

        editor.Paste();
        var firstRoot = Assert.Single(editor.SelectedIds);
        var first = editor.Document.GetNode(firstRoot);
        editor.Paste();
        var second = editor.Document.GetNode(Assert.Single(editor.SelectedIds));

        AssertRect(section.X + 24, section.Y + 24, section.Width, section.Height, first.Bounds);
        AssertRect(section.X + 48, section.Y + 48, section.Width, section.Height, second.Bounds);
        Assert.Equal(DiagramNodeKind.Section, first.Kind);
        var pastedChildren = editor.Sections.Descendants(first.Id);
        Assert.Equal(2, pastedChildren.Count);
        Assert.All(pastedChildren, child => Assert.Equal(first.Id, child.ParentId));
        Assert.DoesNotContain(pastedChildren, child => child.Id == a.Id || child.Id == b.Id);
        var pastedIds = pastedChildren.Select(child => child.Id).ToHashSet();
        var pastedWires = editor.Document.Wires.Where(wire => wire.From.AttachedNodeId is { } id && pastedIds.Contains(id)).ToArray();
        Assert.Equal(2, pastedWires.Length);
        Assert.Contains(pastedWires, wire => wire.To.AttachedNodeId is { } id && pastedIds.Contains(id));
        var pastedLoose = Assert.IsType<DiagramWireEnd.Loose>(Assert.Single(pastedWires, wire => wire.To is DiagramWireEnd.Loose).To);
        AssertPoint(((DiagramWireEnd.Loose)loose.To).Point + new GeoPoint(24, 24), pastedLoose.Point);
        Assert.Contains(pastedWires, wire => wire.Label == inner.Label && wire.Id != inner.Id);
    }

    [Fact]
    public void WiresLeavingTheCopyAreNotCopied()
    {
        var editor = NewEditor();
        var (_, a, _, _, _) = BuildSectionWithWires(editor);
        var outside = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(1500, 100));
        editor.AddWire(Attached(a.Id), Attached(outside.Id));
        var wiresBefore = editor.Document.Wires.Count;

        editor.Select(a.Id);
        editor.Copy();
        editor.Paste();

        Assert.Equal(wiresBefore, editor.Document.Wires.Count);
    }

    [Fact]
    public void PastedRootsJoinTheSectionUnderThem()
    {
        var editor = NewEditor();
        var section = editor.AddNode(DiagramNodeKind.Section, new GeoPoint(240, 160));
        var outside = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(100, -60));
        Assert.Null(outside.ParentId);

        editor.Copy();
        for (var i = 0; i < 3; i++)
        {
            editor.Paste();
        }

        var pasted = editor.Document.GetNode(Assert.Single(editor.SelectedIds));
        AssertRect(outside.X + 72, outside.Y + 72, 160, 80, pasted.Bounds);
        Assert.Equal(section.Id, pasted.ParentId);
    }

    [Fact]
    public void PasteAtCentresTheCopyOnTheGridNearThePointAndJoinsTheSectionThere()
    {
        var editor = NewEditor();
        var section = editor.AddNode(DiagramNodeKind.Section, new GeoPoint(240, 160));
        editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(100, -400));
        editor.Copy();

        editor.PasteAt(new GeoPoint(243, 157));

        var pasted = editor.Document.GetNode(Assert.Single(editor.SelectedIds));
        AssertRect(160, 120, 160, 80, pasted.Bounds);
        Assert.Equal(section.Id, pasted.ParentId);
        Assert.Equal(3, editor.Document.Nodes.Count);
    }

    [Fact]
    public void PasteAtMovesTheWholeCopyByOneOffset()
    {
        var editor = NewEditor();
        var (section, a, b, _, loose) = BuildSectionWithWires(editor);
        editor.Select(section.Id);
        editor.Copy();

        editor.PasteAt(new GeoPoint(1240, 1160));

        var root = editor.Document.GetNode(Assert.Single(editor.SelectedIds));
        AssertRect(section.X + 1000, section.Y + 1000, section.Width, section.Height, root.Bounds);
        var children = editor.Sections.Descendants(root.Id);
        Assert.Contains(children, child => child.Bounds == a.Bounds.Offset(1000, 1000));
        Assert.Contains(children, child => child.Bounds == b.Bounds.Offset(1000, 1000));
        var pastedLoose = editor.Document.Wires.Select(wire => wire.To).OfType<DiagramWireEnd.Loose>().Last();
        AssertPoint(((DiagramWireEnd.Loose)loose.To).Point + new GeoPoint(1000, 1000), pastedLoose.Point);
    }

    [Fact]
    public void CutRemovesTheSelectionAndPasteBringsItBack()
    {
        var editor = NewEditor();
        var node = editor.AddNode(DiagramNodeKind.Diamond, new GeoPoint(0, 0));

        editor.Cut();
        Assert.Empty(editor.Document.Nodes);
        Assert.True(editor.CanPaste);

        editor.Paste();
        var pasted = Assert.Single(editor.Document.Nodes);
        Assert.NotEqual(node.Id, pasted.Id);
        Assert.Equal(DiagramNodeKind.Diamond, pasted.Kind);
    }

    [Fact]
    public void DuplicateLeavesTheClipboardAlone()
    {
        var editor = NewEditor();
        var copied = editor.AddNode(DiagramNodeKind.Ellipse, new GeoPoint(0, 0));
        editor.Copy();
        var duplicated = editor.AddNode(DiagramNodeKind.Hexagon, new GeoPoint(500, 0));

        editor.Duplicate();
        var duplicate = editor.Document.GetNode(Assert.Single(editor.SelectedIds));
        editor.Paste();
        var pasted = editor.Document.GetNode(Assert.Single(editor.SelectedIds));

        Assert.Equal(DiagramNodeKind.Hexagon, duplicate.Kind);
        AssertRect(duplicated.X + 24, duplicated.Y + 24, duplicated.Width, duplicated.Height, duplicate.Bounds);
        Assert.Equal(DiagramNodeKind.Ellipse, pasted.Kind);
        AssertRect(copied.X + 24, copied.Y + 24, copied.Width, copied.Height, pasted.Bounds);
    }

    [Fact]
    public void WireOnlySelectionCannotBeCopied()
    {
        var editor = NewEditor();
        var node = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(0, 0));
        editor.AddWire(Attached(node.Id), Loose(500, 0));

        editor.Copy();
        editor.Duplicate();

        Assert.False(editor.CanPaste);
        Assert.Single(editor.Document.Wires);
    }

    [Fact]
    public void PasteAndDuplicateKeepTheFonts()
    {
        var editor = NewEditor();
        var a = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(0, 0));
        var b = editor.AddNode(DiagramNodeKind.Text, new GeoPoint(600, 0));
        var wire = editor.AddWire(Attached(a.Id), Attached(b.Id));
        editor.Select([a.Id, b.Id, wire.Id]);
        editor.SetFontFamily("Georgia");
        editor.Select([a.Id, wire.Id]);
        editor.SetFontSize(22);
        var styles = editor.Document.Nodes.Select(node => node.TextStyle).Concat(editor.Document.Wires.Select(item => item.TextStyle)).ToArray();
        editor.Select([a.Id, b.Id, wire.Id]);

        editor.Copy();
        editor.Paste();
        editor.Duplicate();

        Assert.Equal(6, editor.Document.Nodes.Count);
        Assert.Equal(styles[..2], editor.Document.Nodes.Skip(2).Take(2).Select(node => node.TextStyle));
        Assert.Equal(styles[..2], editor.Document.Nodes.Skip(4).Select(node => node.TextStyle));
        Assert.All(editor.Document.Wires, item => Assert.Equal(styles[2], item.TextStyle));
        Assert.Equal(("Georgia", 22d), (styles[2].FontFamily, styles[2].FontSize));
        Assert.Equal(("Georgia", (double?)null), (styles[1].FontFamily, styles[1].FontSize));
    }

    [Fact]
    public void PasteIntoAnotherDocumentCarriesImages()
    {
        var editor = NewEditor();
        var imageId = editor.AddImage(PngImage(64, 32), "image/png");
        editor.AddImageNode(new GeoPoint(0, 0), imageId, 64, 32, "chart");
        editor.Copy();

        editor.NewDocument();
        editor.Paste();

        var pasted = Assert.Single(editor.Document.Nodes);
        Assert.NotNull(pasted.ImageId);
        Assert.Equal(PngImage(64, 32), editor.Document.Images[pasted.ImageId!].Data.ToArray());
    }

    private static (DiagramNode Section, DiagramNode A, DiagramNode B, DiagramWire Inner, DiagramWire Loose) BuildSectionWithWires(DiagramEditor editor)
    {
        var section = editor.AddNode(DiagramNodeKind.Section, new GeoPoint(240, 160));
        var a = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(100, 100));
        var b = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(380, 220));
        var inner = editor.AddWire(Attached(a.Id, DiagramPortSide.East), Attached(b.Id));
        editor.SetLabel(inner.Id, "inner");
        inner = editor.Document.GetWire(inner.Id);
        var loose = editor.AddWire(Attached(b.Id), Loose(700, 500));
        return (editor.Document.GetNode(section.Id), a, b, inner, loose);
    }
}
