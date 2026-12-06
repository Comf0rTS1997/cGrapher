using CGrapher.Core.Editing;
using CGrapher.Core.Geometry;
using CGrapher.Core.Model;
using CGrapher.Core.Palette;
using static CGrapher.Core.Tests.TestDiagrams;

namespace CGrapher.Core.Tests;

public sealed class EditorSessionTests
{
    [Fact]
    public void ChangeEventCarriesWhatChanged()
    {
        var editor = NewEditor();
        var events = new List<DiagramEditorChanges>();
        editor.Changed += (_, args) => events.Add(args.Changes);

        var node = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(80, 40));
        editor.ClearSelection();
        editor.Select(node.Id);
        editor.Copy();
        editor.BeginMove(node.Id, new GeoPoint(80, 40), false);
        editor.UpdateMove(new GeoPoint(300, 40), 1, false);
        editor.EndMove();

        Assert.Equal(
            [
                DiagramEditorChanges.Content | DiagramEditorChanges.Selection | DiagramEditorChanges.Commands,
                DiagramEditorChanges.Selection,
                DiagramEditorChanges.Selection,
                DiagramEditorChanges.Commands,
                DiagramEditorChanges.Selection,
                DiagramEditorChanges.Content,
                DiagramEditorChanges.Content | DiagramEditorChanges.Commands,
            ],
            events);
    }

    [Fact]
    public void SelectionOperationsValidateIdsAndSelectAllSkipsWires()
    {
        var editor = NewEditor();
        var a = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(80, 40));
        var b = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(480, 40));
        var wire = editor.AddWire(Attached(a.Id), Attached(b.Id));

        editor.SelectAll();
        Assert.True(editor.SelectedIds.SetEquals([a.Id, b.Id]));

        editor.ToggleSelection(a.Id);
        editor.AddToSelection([wire.Id]);
        Assert.True(editor.SelectedIds.SetEquals([b.Id, wire.Id]));
        Assert.Equal([b], editor.SelectedNodes);
        Assert.Equal([wire], editor.SelectedWires);
        Assert.Throws<ArgumentException>(() => editor.Select("nope"));
    }

    [Fact]
    public void MarqueeAddsToTheStartingSelection()
    {
        var editor = NewEditor();
        var a = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(80, 40));
        var b = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(480, 40));

        editor.BeginMarquee(true);
        editor.UpdateMarquee(new GeoRect(-10, -10, 100, 100));
        editor.EndMarquee();
        Assert.True(editor.SelectedIds.SetEquals([a.Id, b.Id]));

        editor.BeginMarquee(false);
        Assert.Empty(editor.SelectedIds);
        editor.UpdateMarquee(new GeoRect(390, -10, 20, 20));
        editor.UpdateMarquee(new GeoRect(-10, -10, 20, 20));
        editor.EndMarquee();
        Assert.Equal([a.Id], editor.SelectedIds);
    }

    [Fact]
    public void InPlaceEditTrimsAndDeletesEmptyText()
    {
        var editor = NewEditor();
        var shape = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(80, 40));
        var text = editor.AddNode(DiagramNodeKind.Text, new GeoPoint(80, 400));

        editor.CommitLabelEdit(shape.Id, "  Load config \n");
        editor.CommitLabelEdit(text.Id, "   ");

        Assert.Equal("Load config", editor.Document.GetNode(shape.Id).Label);
        Assert.Null(editor.Document.FindNode(text.Id));
        Assert.DoesNotContain(text.Id, editor.SelectedIds);
    }

    [Fact]
    public void PaneLabelKeepsTheTextAsTyped()
    {
        var editor = NewEditor();
        var shape = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(80, 40));
        var wire = editor.AddWireWithLooseEnd(Attached(shape.Id), new GeoPoint(400, 0));

        editor.SetLabel(shape.Id, " two\nlines ");
        editor.SetLabel(wire.Id, "yes");

        Assert.Equal(" two\nlines ", editor.Document.GetNode(shape.Id).Label);
        Assert.Equal("yes", editor.Document.GetWire(wire.Id).Label);
    }

    [Fact]
    public void ShapeKindChangesButSectionsStaySections()
    {
        var editor = NewEditor();
        var shape = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(80, 40));
        var section = editor.AddNode(DiagramNodeKind.Section, new GeoPoint(2000, 0));

        editor.SetNodeKind(shape.Id, DiagramNodeKind.Cylinder);

        Assert.Equal(DiagramNodeKind.Cylinder, editor.Document.GetNode(shape.Id).Kind);
        Assert.Throws<InvalidOperationException>(() => editor.SetNodeKind(shape.Id, DiagramNodeKind.Section));
        Assert.Throws<InvalidOperationException>(() => editor.SetNodeKind(section.Id, DiagramNodeKind.Rectangle));
    }

    [Fact]
    public void NumericGeometryMovesContentsAppliesMinimumsAndUpdatesMembership()
    {
        var editor = NewEditor();
        var section = editor.AddNode(DiagramNodeKind.Section, new GeoPoint(240, 160));
        var child = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(100, 100));

        editor.SetNodeGeometry(section.Id, new GeoRect(100, 100, 10, 10));

        AssertRect(100, 100, 80, 80, editor.Document.GetNode(section.Id).Bounds);
        AssertRect(120, 160, 160, 80, editor.Document.GetNode(child.Id).Bounds);
        Assert.Null(editor.Document.GetNode(child.Id).ParentId);

        editor.SetNodeGeometry(child.Id, new GeoRect(100, 100, 5, 500));
        AssertRect(100, 100, 24, 500, editor.Document.GetNode(child.Id).Bounds);
        Assert.Throws<ArgumentOutOfRangeException>(() => editor.SetNodeGeometry(child.Id, new GeoRect(double.NaN, 0, 1, 1)));
    }

    [Fact]
    public void DeleteRemovesSelectedWiresAndAttachedWires()
    {
        var editor = NewEditor();
        var a = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(80, 40));
        var b = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(480, 40));
        var c = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(880, 40));
        var ab = editor.AddWire(Attached(a.Id), Attached(b.Id));
        editor.AddWire(Attached(b.Id), Attached(c.Id));
        var ca = editor.AddWire(Attached(c.Id), Attached(a.Id));

        editor.Select([ab.Id, c.Id]);
        editor.DeleteSelection();

        Assert.Equal([a.Id, b.Id], editor.Document.Nodes.Select(node => node.Id));
        Assert.Empty(editor.Document.Wires);
        Assert.DoesNotContain(ca, editor.Document.Wires);
    }

    [Fact]
    public void NewDocumentStartsCleanButKeepsCustomColours()
    {
        var editor = NewEditor();
        editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(80, 40));
        editor.AddCustomColor(PaletteRgb.Parse("#abcdef"), PaletteTheme.Light);
        var document = editor.Document;
        var replaced = false;
        editor.Changed += (_, args) => replaced |= args.DocumentReplaced;

        editor.NewDocument();

        Assert.Same(document, editor.Document);
        Assert.Empty(editor.Document.Nodes);
        Assert.Single(editor.Document.CustomColors);
        Assert.False(editor.CanUndo);
        Assert.False(editor.IsDirty);
        Assert.True(replaced);
    }

    [Fact]
    public void BoundsHelpersFeedTheCameraFit()
    {
        var editor = NewEditor();
        Assert.Null(editor.ContentBounds);
        var a = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(80, 40));
        editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(480, 240));

        AssertRect(0, 0, 560, 280, editor.ContentBounds!.Value);
        editor.Select(a.Id);
        AssertRect(0, 0, 160, 80, editor.FitSelectionBounds!.Value);
        editor.ClearSelection();
        AssertRect(0, 0, 560, 280, editor.FitSelectionBounds!.Value);
    }
}
