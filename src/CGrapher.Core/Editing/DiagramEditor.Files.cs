using CGrapher.Core.History;
using CGrapher.Core.Model;

namespace CGrapher.Core.Editing;

public sealed partial class DiagramEditor
{
    private int documentGeneration;

    /// <summary>Clears the canvas and starts a fresh history; custom colours are kept like a recent-colours list.</summary>
    public void NewDocument()
    {
        var fresh = new DiagramDocument();
        fresh.SetCustomColors(Document.CustomColors);
        ReplaceDocument(fresh);
    }

    /// <summary>Loads .cgraph JSON; on a <see cref="Serialization.DiagramFileException"/> the current document is untouched.</summary>
    public void Load(string json) => ReplaceDocument(serializer.Deserialize(json));

    /// <summary>Loads .cgraph JSON from a stream; continues on the caller's context so <see cref="Changed"/> fires on the UI thread.</summary>
    public async Task LoadAsync(Stream stream, CancellationToken cancellationToken)
    {
        var loaded = await serializer.DeserializeAsync(stream, cancellationToken);
        ReplaceDocument(loaded);
    }

    /// <summary>Ends a running gesture, settles pending edits and returns the .cgraph JSON; call <see cref="MarkSaved"/> once it is written.</summary>
    public string Serialize()
    {
        SettleLiveEdits();
        return serializer.Serialize(Document);
    }

    /// <summary>Writes .cgraph JSON to the stream, then marks exactly the written content saved, even if edits arrived meanwhile.</summary>
    public async Task SaveAsync(Stream stream, CancellationToken cancellationToken)
    {
        SettleLiveEdits();
        var written = history.Current;
        var generation = documentGeneration;
        await serializer.SerializeAsync(stream, Document, cancellationToken);

        // A document opened during the write has its own saved state.
        if (generation != documentGeneration)
        {
            return;
        }

        history.MarkSaved(written);
        Notify(DiagramEditorChanges.Commands);
    }

    /// <summary>Records the committed content as saved, clearing <see cref="IsDirty"/>; a running gesture stays unsaved.</summary>
    public void MarkSaved()
    {
        CompletePendingEdit();
        history.MarkSaved();
        Notify(DiagramEditorChanges.Commands);
    }

    private void ReplaceDocument(DiagramDocument source)
    {
        InterruptGesture();

        // The history starts over, so recording the pending edit first would change nothing.
        pendingEdit = null;
        Document.ReplaceContents(source);
        selection.Clear();
        history.Reset(HistorySnapshot.Capture(Document));
        documentGeneration++;
        Notify(DiagramEditorChanges.Content | DiagramEditorChanges.Selection | DiagramEditorChanges.Commands | DiagramEditorChanges.Document);
    }
}
