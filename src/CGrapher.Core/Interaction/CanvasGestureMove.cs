using CGrapher.Core.Editing;
using CGrapher.Core.Geometry;

namespace CGrapher.Core.Interaction;

/// <summary>Drags the selection roots and selected wires' loose ends with snapping and guides; a click without movement finishes the selection change.</summary>
internal sealed class CanvasGestureMove : CanvasGesture
{
    private readonly GeoPoint start;
    private DiagramEditorMoveFeedback feedback = DiagramEditorMoveFeedback.NotMoved;
    private bool dragging;

    public CanvasGestureMove(CanvasGestureContext context, string objectId, GeoPoint world, bool toggle)
        : base(context)
    {
        start = world;
        context.Editor.BeginMove(objectId, world, toggle);
    }

    public override CanvasGestureKind Kind => CanvasGestureKind.Move;

    public override CanvasCursor Cursor => CanvasCursor.Move;

    public override bool IsStale => !Context.Editor.IsGestureActive;

    // A finger rolls further than a mouse jitters, so nothing moves until the press passes the device's slop.
    public override CanvasGesture Move(CanvasPointerInput input, GeoPoint world)
    {
        dragging |= Context.ScreenDistance(start, world) > input.DragSlop;
        if (dragging)
        {
            feedback = Context.Editor.UpdateMove(world, Context.Zoom, input.HasAlt);
        }

        return this;
    }

    public override void Release(CanvasPointerInput input, GeoPoint world) => Context.Editor.EndMove();

    public override void Cancel() => Context.Editor.CancelMove();

    public override void AddOverlay(CanvasOverlayBuilder overlay)
    {
        if (feedback.DropTargetId is { } sectionId && Context.Editor.Document.FindNode(sectionId) is { } section)
        {
            overlay.SetDropTarget(section);
        }

        overlay.AddGuides(feedback.Guides);
    }
}
