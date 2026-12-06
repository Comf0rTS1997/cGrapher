namespace CGrapher.Core.Editing;

public sealed partial class DiagramEditor
{
    private void EnsureNoGesture()
    {
        if (IsGestureActive)
        {
            throw new InvalidOperationException("Another gesture is still in progress; end or cancel it first.");
        }
    }

    private static InvalidOperationException NoGesture(string gesture) => new($"No {gesture} gesture is in progress.");

    /// <summary>First step of every command that reads, changes or records content, so it never sees or commits half-dragged state.</summary>
    private void SettleLiveEdits()
    {
        InterruptGesture();
        CompletePendingEdit();
    }

    /// <summary>Ends a running gesture early: moves and resizes are restored, a draw is dropped and a marquee keeps what it caught.</summary>
    private void InterruptGesture()
    {
        if (!IsGestureActive)
        {
            return;
        }

        var restored = move is { HasMoved: true } || resize is { HasResized: true };
        RestoreMoveOrigins();
        RestoreResizeOrigin();
        move = null;
        resize = null;
        draw = null;
        marqueeBase = null;
        Notify(restored ? DiagramEditorChanges.GestureInterrupted | DiagramEditorChanges.Content : DiagramEditorChanges.GestureInterrupted);
    }
}
