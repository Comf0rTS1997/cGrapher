using CGrapher.Core.Geometry;
using CGrapher.Core.History;
using CGrapher.Core.Model;
using static CGrapher.Core.Tests.TestDiagrams;

namespace CGrapher.Core.Tests;

public sealed class HistoryTests
{
    [Fact]
    public void CommitIsANoOpWhenNothingChanged()
    {
        var document = Document([Rect("a", 0, 0, 10, 10)]);
        var history = new HistoryStack(HistorySnapshot.Capture(document));

        Assert.False(history.Commit(HistorySnapshot.Capture(document)));
        document.ReplaceNode(document.GetNode("a").WithPosition(0, 0));
        Assert.False(history.Commit(HistorySnapshot.Capture(document)));
        Assert.False(history.CanUndo);
    }

    [Fact]
    public void UndoAndRedoWalkTheSnapshots()
    {
        var document = Document([Rect("a", 0, 0, 10, 10)]);
        var history = new HistoryStack(HistorySnapshot.Capture(document));
        var first = history.Current;
        document.ReplaceNode(document.GetNode("a").WithPosition(5, 5));
        Assert.True(history.Commit(HistorySnapshot.Capture(document)));
        var second = history.Current;

        Assert.Same(first, history.Undo());
        Assert.True(history.CanRedo);
        Assert.Null(history.Undo());
        Assert.Same(second, history.Redo());
        Assert.Null(history.Redo());
    }

    [Fact]
    public void NewCommitClearsRedo()
    {
        var document = Document([Rect("a", 0, 0, 10, 10)]);
        var history = new HistoryStack(HistorySnapshot.Capture(document));
        document.ReplaceNode(document.GetNode("a").WithPosition(5, 5));
        history.Commit(HistorySnapshot.Capture(document));
        history.Undo();

        document.ReplaceNode(document.GetNode("a").WithPosition(9, 9));
        history.Commit(HistorySnapshot.Capture(document));

        Assert.False(history.CanRedo);
    }

    [Fact]
    public void HistoryKeepsTheNewestTwoHundredSteps()
    {
        var document = Document([Rect("a", 0, 0, 10, 10)]);
        var history = new HistoryStack(HistorySnapshot.Capture(document));

        for (var i = 1; i <= HistoryStack.Limit + 50; i++)
        {
            document.ReplaceNode(document.GetNode("a").WithPosition(i, 0));
            history.Commit(HistorySnapshot.Capture(document));
        }

        Assert.Equal(HistoryStack.Limit, history.UndoCount);
        HistorySnapshot? oldest = null;
        while (history.Undo() is { } snapshot)
        {
            oldest = snapshot;
        }

        Assert.Equal(50, oldest!.Nodes[0].X);
    }

    [Fact]
    public void DirtyTracksTheSavedSnapshotByContent()
    {
        var document = Document([Rect("a", 0, 0, 10, 10)]);
        var history = new HistoryStack(HistorySnapshot.Capture(document));
        Assert.False(history.IsDirty);

        document.ReplaceNode(document.GetNode("a").WithPosition(5, 5));
        history.Commit(HistorySnapshot.Capture(document));
        Assert.True(history.IsDirty);

        history.MarkSaved();
        Assert.False(history.IsDirty);
        history.Undo();
        Assert.True(history.IsDirty);
        history.Redo();
        Assert.False(history.IsDirty);
    }

    [Fact]
    public void EditorUndoRestoresContentAndPrunesSelection()
    {
        var editor = NewEditor();
        var node = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(80, 40));
        Assert.True(editor.IsDirty);

        editor.Undo();

        Assert.Empty(editor.Document.Nodes);
        Assert.Empty(editor.SelectedIds);
        Assert.False(editor.IsDirty);
        Assert.True(editor.CanRedo);

        editor.Redo();
        Assert.Equal(node, Assert.Single(editor.Document.Nodes));
    }

    [Fact]
    public void ImagesSurviveUndoBecauseTheStoreIsAppendOnly()
    {
        var editor = NewEditor();
        var imageId = editor.AddImage(PngImage(100, 50), "image/png");
        editor.AddImageNode(new GeoPoint(0, 0), imageId, 100, 50, "logo");

        editor.Undo();
        editor.Redo();

        Assert.True(editor.Document.Images.ContainsKey(imageId));
        Assert.Equal(imageId, editor.Document.Nodes[0].ImageId);
    }
}
