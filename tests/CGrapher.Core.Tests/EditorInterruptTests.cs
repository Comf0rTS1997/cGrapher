using System.Text;
using CGrapher.Core.Editing;
using CGrapher.Core.Geometry;
using CGrapher.Core.Model;
using CGrapher.Core.Serialization;
using static CGrapher.Core.Tests.TestDiagrams;

namespace CGrapher.Core.Tests;

/// <summary>Commands issued while a gesture runs end it first, so they never see or record half-dragged content.</summary>
public sealed class EditorInterruptTests
{
    [Fact]
    public void DeleteDuringAResizeRestoresTheNodeBeforeDeletingIt()
    {
        var editor = NewEditor();
        var node = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(80, 40));
        var events = new List<DiagramEditorChanges>();
        editor.BeginResize(node.Id, GeoCorner.SouthEast, new GeoPoint(160, 80));
        editor.UpdateResize(new GeoPoint(300, 200), false, false);
        editor.Changed += (_, args) => events.Add(args.Changes);

        editor.DeleteSelection();

        Assert.False(editor.IsGestureActive);
        Assert.Empty(editor.Document.Nodes);
        Assert.Equal(DiagramEditorChanges.GestureInterrupted | DiagramEditorChanges.Content, events[0]);
        Assert.Throws<InvalidOperationException>(() => editor.UpdateResize(new GeoPoint(400, 300), false, false));
        editor.Undo();
        AssertRect(0, 0, 160, 80, editor.Document.GetNode(node.Id).Bounds);
    }

    [Fact]
    public void DuplicateDuringAMoveCopiesTheRestoredNodesAsOneStep()
    {
        var editor = NewEditor();
        var node = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(80, 40));
        editor.BeginMove(node.Id, new GeoPoint(80, 40), false);
        editor.UpdateMove(new GeoPoint(480, 40), 1, true);

        editor.Duplicate();

        Assert.False(editor.IsGestureActive);
        AssertPoint(0, 0, editor.Document.GetNode(node.Id).Bounds.TopLeft);
        AssertPoint(DiagramEditor.PasteOffset, DiagramEditor.PasteOffset, editor.Document.Nodes[1].Bounds.TopLeft);
        editor.Undo();
        Assert.Equal(node, Assert.Single(editor.Document.Nodes));
    }

    [Fact]
    public void PasteDuringAMoveRecordsNoHalfDraggedStep()
    {
        var editor = NewEditor();
        var node = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(80, 40));
        editor.Copy();
        editor.BeginMove(node.Id, new GeoPoint(80, 40), false);
        editor.UpdateMove(new GeoPoint(480, 240), 1, true);

        editor.Paste();
        AssertPoint(0, 0, editor.Document.GetNode(node.Id).Bounds.TopLeft);
        editor.Undo();

        Assert.Equal(node, Assert.Single(editor.Document.Nodes));
        editor.Undo();
        Assert.Empty(editor.Document.Nodes);
    }

    [Fact]
    public void DeleteDuringAMarqueeDeletesWhatItCaughtAndEndsIt()
    {
        var editor = NewEditor();
        var a = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(80, 40));
        var b = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(480, 40));
        var far = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(1280, 40));
        editor.Select(a.Id);
        editor.BeginMarquee(true);
        editor.UpdateMarquee(new GeoRect(390, -10, 20, 20));

        editor.DeleteSelection();

        Assert.False(editor.IsGestureActive);
        Assert.Equal([far.Id], editor.Document.Nodes.Select(node => node.Id));
        Assert.Empty(editor.SelectedIds);
        Assert.Throws<InvalidOperationException>(() => editor.UpdateMarquee(new GeoRect(-10, -10, 2000, 100)));
        editor.Undo();
        Assert.Equal([a.Id, b.Id, far.Id], editor.Document.Nodes.Select(node => node.Id));
    }

    [Fact]
    public void InterruptingADrawDropsItWithoutAContentChange()
    {
        var editor = NewEditor();
        editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(80, 40));
        var events = new List<DiagramEditorChanges>();
        editor.BeginDraw(DiagramNodeKind.Ellipse, new GeoPoint(500, 500));
        editor.UpdateDraw(new GeoPoint(700, 600), false, false);
        editor.Changed += (_, args) => events.Add(args.Changes);

        editor.DeleteSelection();

        Assert.False(editor.IsGestureActive);
        Assert.Empty(editor.Document.Nodes);
        Assert.Equal(DiagramEditorChanges.GestureInterrupted, events[0]);
        Assert.True(new DiagramEditorChangedEventArgs(events[0]).GestureInterrupted);
    }

    [Fact]
    public void LiveEditsEndARunningGestureFirst()
    {
        var editor = NewEditor();
        var node = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(80, 40));
        editor.BeginMove(node.Id, new GeoPoint(80, 40), false);
        editor.UpdateMove(new GeoPoint(480, 40), 1, true);

        editor.Nudge(5, 0);
        editor.CompleteNudge();
        editor.BeginResize(node.Id, GeoCorner.SouthEast, new GeoPoint(165, 80));
        editor.UpdateResize(new GeoPoint(400, 300), false, false);
        editor.UpdateLabel(node.Id, "typed");
        editor.CompletePendingEdit();

        Assert.False(editor.IsGestureActive);
        AssertRect(5, 0, 160, 80, editor.Document.GetNode(node.Id).Bounds);
        Assert.Equal("typed", editor.Document.GetNode(node.Id).Label);
    }

    [Fact]
    public void SerializeDuringAMoveWritesThePreDragStateItThenMarksSaved()
    {
        var editor = NewEditor();
        var node = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(80, 40));
        editor.BeginMove(node.Id, new GeoPoint(80, 40), false);
        editor.UpdateMove(new GeoPoint(480, 240), 1, true);

        var json = editor.Serialize();
        editor.MarkSaved();

        Assert.False(editor.IsGestureActive);
        Assert.False(editor.IsDirty);
        Assert.Equal(editor.Document.Nodes, new DiagramFileSerializer().Deserialize(json).Nodes);
        AssertPoint(0, 0, editor.Document.GetNode(node.Id).Bounds.TopLeft);
    }

    [Fact]
    public async Task SaveAsyncMarksExactlyTheWrittenContentSaved()
    {
        var editor = NewEditor();
        editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(80, 40));
        using var stream = new GatedStream();

        var save = editor.SaveAsync(stream, CancellationToken.None);
        Assert.False(save.IsCompleted);
        editor.AddNode(DiagramNodeKind.Ellipse, new GeoPoint(800, 40));
        stream.Open();
        await save;

        Assert.True(editor.IsDirty);
        Assert.Single(new DiagramFileSerializer().Deserialize(Encoding.UTF8.GetString(stream.ToArray())).Nodes);
        editor.Undo();
        Assert.False(editor.IsDirty);
    }

    [Fact]
    public async Task SaveAsyncLeavesADocumentOpenedMeanwhileClean()
    {
        var editor = NewEditor();
        editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(80, 40));
        using var stream = new GatedStream();

        var save = editor.SaveAsync(stream, CancellationToken.None);
        editor.NewDocument();
        stream.Open();
        await save;

        Assert.False(editor.IsDirty);
    }

    [Fact]
    public void SessionsSurviveTheirTargetVanishingWithoutAnInterrupt()
    {
        var editor = NewEditor();
        var a = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(80, 40));
        var b = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(480, 40));

        editor.BeginResize(b.Id, GeoCorner.SouthEast, new GeoPoint(560, 80));
        editor.Document.RemoveNodes(new HashSet<string>([b.Id]));
        editor.UpdateResize(new GeoPoint(700, 200), false, false);
        Assert.False(editor.IsGestureActive);

        editor.Select([a.Id]);
        editor.BeginMarquee(true);
        editor.Document.RemoveNodes(new HashSet<string>([a.Id]));
        editor.UpdateMarquee(new GeoRect(-10, -10, 20, 20));
        editor.EndMarquee();
        Assert.Empty(editor.SelectedIds);
    }

    [Fact]
    public void AClickedNodeThatVanishedIsNotSelectedOnRelease()
    {
        var editor = NewEditor();
        var a = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(80, 40));
        var b = editor.AddNode(DiagramNodeKind.Rectangle, new GeoPoint(480, 40));
        editor.Select([a.Id, b.Id]);

        editor.BeginMove(a.Id, new GeoPoint(80, 40), false);
        editor.Document.RemoveNodes(new HashSet<string>([a.Id]));
        editor.UpdateMove(new GeoPoint(81, 40), 1, true);
        editor.EndMove();

        Assert.DoesNotContain(a.Id, editor.SelectedIds);
    }

    /// <summary>Memory stream whose writes wait until <see cref="Open"/>, so a test can edit while a save is in flight.</summary>
    private sealed class GatedStream : MemoryStream
    {
        private readonly TaskCompletionSource gate = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public void Open() => gate.SetResult();

        public override async ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken)
        {
            await gate.Task;
            await base.WriteAsync(buffer, cancellationToken);
        }

        public override async Task WriteAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
        {
            await gate.Task;
            await base.WriteAsync(buffer, offset, count, cancellationToken);
        }
    }
}
