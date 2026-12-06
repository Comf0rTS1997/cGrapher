namespace CGrapher.Core.Editing;

public sealed partial class DiagramEditor
{
    private PendingEdit? pendingEdit;

    private enum PendingEditKind
    {
        Nudge,
        Label,
        WireWidth,
    }

    /// <summary>True while live edits (nudges, label typing, width drags) are on the document but not yet recorded as an undo step.</summary>
    public bool HasPendingEdit => pendingEdit is not null;

    /// <summary>Records the pending live edits as one undo step; a no-op when nothing is pending.</summary>
    public void CompletePendingEdit()
    {
        if (pendingEdit is null)
        {
            return;
        }

        CommitAndNotify(DiagramEditorChanges.Content);
    }

    /// <summary>Ends a running gesture, then continues the pending edit with the same kind and targets or records any other one and starts a new one.</summary>
    private PendingEdit ContinuePendingEdit(PendingEditKind kind, IEnumerable<string> targetIds)
    {
        InterruptGesture();
        var targets = targetIds.ToHashSet(StringComparer.Ordinal);
        if (pendingEdit is { } current && current.Matches(kind, targets))
        {
            return current;
        }

        if (pendingEdit is not null)
        {
            Commit();
        }

        pendingEdit = new PendingEdit(kind, targets);
        return pendingEdit;
    }

    /// <summary>Ends a running gesture and completes any pending edit except one of this kind on this target, which the caller's commit records with its own change.</summary>
    private void CompletePendingEditExcept(PendingEditKind kind, string targetId)
    {
        InterruptGesture();
        if (pendingEdit is { } current && current.Matches(kind, [targetId]))
        {
            return;
        }

        CompletePendingEdit();
    }

    /// <summary>Ends the pending edit, giving nudged nodes their new section membership before the content is recorded.</summary>
    private void ApplyPendingEdit()
    {
        if (pendingEdit is not { } pending)
        {
            return;
        }

        pendingEdit = null;
        foreach (var nodeId in pending.ReparentIds.Where(Document.ContainsObject))
        {
            Sections.AutoParent(nodeId);
        }
    }

    private sealed class PendingEdit(PendingEditKind kind, IReadOnlySet<string> targetIds)
    {
        public PendingEditKind Kind { get; } = kind;

        /// <summary>Nodes whose section membership is updated when the edit is recorded.</summary>
        public HashSet<string> ReparentIds { get; } = new(StringComparer.Ordinal);

        public bool Matches(PendingEditKind otherKind, IEnumerable<string> otherTargetIds) =>
            Kind == otherKind && targetIds.SetEquals(otherTargetIds);
    }
}
