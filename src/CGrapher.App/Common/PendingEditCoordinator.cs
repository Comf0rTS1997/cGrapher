using CGrapher.Core.Editing;

namespace CGrapher.App.Common;

/// <summary>Lets document commands end the label and slider edits views keep open, so no command runs against stale input.</summary>
public sealed class PendingEditCoordinator
{
    private readonly DiagramEditor editor;

    public PendingEditCoordinator(DiagramEditor editor)
    {
        this.editor = editor;
    }

    /// <summary>Raised by <see cref="CommitAll"/>; editors with typed but unrecorded input commit it synchronously.</summary>
    public event EventHandler? CommitRequested;

    /// <summary>Commits every open edit and records pending live edits as their own undo step.</summary>
    public void CommitAll()
    {
        CommitRequested?.Invoke(this, EventArgs.Empty);
        editor.CompletePendingEdit();
    }
}
