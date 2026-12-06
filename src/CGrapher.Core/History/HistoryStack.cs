namespace CGrapher.Core.History;

/// <summary>Snapshot-based undo/redo with a size limit and dirty tracking against the last saved state.</summary>
public sealed class HistoryStack
{
    public const int Limit = 200;

    private readonly LinkedList<HistorySnapshot> undo = new();
    private readonly Stack<HistorySnapshot> redo = new();
    private HistorySnapshot saved;

    public HistoryStack(HistorySnapshot initial)
    {
        ArgumentNullException.ThrowIfNull(initial);
        Current = initial;
        saved = initial;
    }

    /// <summary>The most recently committed or restored snapshot.</summary>
    public HistorySnapshot Current { get; private set; }

    public bool CanUndo => undo.Count > 0;

    public bool CanRedo => redo.Count > 0;

    public int UndoCount => undo.Count;

    /// <summary>True when the current content differs from the last saved or loaded content.</summary>
    public bool IsDirty => !Current.ContentEquals(saved);

    /// <summary>Records a new state; returns false and changes nothing when the content is unchanged.</summary>
    public bool Commit(HistorySnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        if (snapshot.ContentEquals(Current))
        {
            return false;
        }

        undo.AddLast(Current);
        if (undo.Count > Limit)
        {
            undo.RemoveFirst();
        }

        redo.Clear();
        Current = snapshot;
        return true;
    }

    /// <summary>Steps back and returns the state to restore, or null when there is nothing to undo.</summary>
    public HistorySnapshot? Undo()
    {
        if (undo.Last is not { } last)
        {
            return null;
        }

        undo.RemoveLast();
        redo.Push(Current);
        Current = last.Value;
        return Current;
    }

    /// <summary>Steps forward and returns the state to restore, or null when there is nothing to redo.</summary>
    public HistorySnapshot? Redo()
    {
        if (!redo.TryPop(out var next))
        {
            return null;
        }

        undo.AddLast(Current);
        Current = next;
        return Current;
    }

    public void MarkSaved() => MarkSaved(Current);

    /// <summary>Records a snapshot taken earlier as the saved state, for saves that finish after further edits.</summary>
    public void MarkSaved(HistorySnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        saved = snapshot;
    }

    /// <summary>Starts a fresh history whose only state is also the saved state, as after New or Open.</summary>
    public void Reset(HistorySnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        undo.Clear();
        redo.Clear();
        Current = snapshot;
        saved = snapshot;
    }
}
