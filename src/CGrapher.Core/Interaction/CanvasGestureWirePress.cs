namespace CGrapher.Core.Interaction;

/// <summary>Press on a wire: selects it (Shift/Ctrl toggles) and ignores dragging.</summary>
internal sealed class CanvasGestureWirePress : CanvasGesture
{
    public CanvasGestureWirePress(CanvasGestureContext context, string wireId, bool toggle)
        : base(context)
    {
        if (toggle)
        {
            context.Editor.ToggleSelection(wireId);
        }
        else if (!context.Editor.SelectedIds.Contains(wireId))
        {
            context.Editor.Select(wireId);
        }
    }

    public override CanvasGestureKind Kind => CanvasGestureKind.WirePress;

    public override CanvasCursor Cursor => CanvasCursor.Hand;

    public override bool IsPassive => true;
}
