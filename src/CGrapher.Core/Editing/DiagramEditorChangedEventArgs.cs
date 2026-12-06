namespace CGrapher.Core.Editing;

/// <summary>Payload of <see cref="DiagramEditor.Changed"/>.</summary>
public sealed class DiagramEditorChangedEventArgs(DiagramEditorChanges changes) : EventArgs
{
    public DiagramEditorChanges Changes { get; } = changes;

    public bool ContentChanged => Changes.HasFlag(DiagramEditorChanges.Content);

    public bool SelectionChanged => Changes.HasFlag(DiagramEditorChanges.Selection);

    public bool CommandsChanged => Changes.HasFlag(DiagramEditorChanges.Commands);

    public bool DocumentReplaced => Changes.HasFlag(DiagramEditorChanges.Document);

    public bool GestureInterrupted => Changes.HasFlag(DiagramEditorChanges.GestureInterrupted);
}
