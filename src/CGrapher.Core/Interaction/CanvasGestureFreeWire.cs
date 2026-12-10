using CGrapher.Core.Editing;
using CGrapher.Core.Geometry;
using CGrapher.Core.HitTesting;
using CGrapher.Core.Model;

namespace CGrapher.Core.Interaction;

/// <summary>Wire tool drag from empty canvas: a new wire with a loose start that attaches its end to a node or leaves it loose.</summary>
internal sealed class CanvasGestureFreeWire : CanvasGesture
{
    private readonly GeoPoint press;
    private readonly DiagramWireEnd.Loose from;
    private readonly DiagramRouting routing;
    private DiagramEditorLinkPreview? preview;

    /// <summary>The start snaps to the grid unless Alt is held at the press.</summary>
    public CanvasGestureFreeWire(CanvasGestureContext context, GeoPoint world, bool bypassSnapping)
        : base(context)
    {
        press = world;
        from = context.Editor.LooseEndAt(world, bypassSnapping);
        routing = context.Editor.Settings.DefaultWireRouting;
    }

    public override CanvasGestureKind Kind => CanvasGestureKind.FreeWire;

    public override CanvasCursor Cursor => CanvasCursor.Crosshair;

    public override CanvasGesture Move(CanvasPointerInput input, GeoPoint world)
    {
        if (preview is not null || Context.ScreenDistance(press, world) >= input.DragSlop)
        {
            preview = Preview(input, world);
        }

        return this;
    }

    // A click or short drag adds nothing, like a wire dropped near its start after a connect.
    public override void Release(CanvasPointerInput input, GeoPoint world)
    {
        if (Context.ScreenDistance(press, world) < HitTestTolerances.NewWireEndMinDrag)
        {
            return;
        }

        var end = Preview(input, world).ProposedEnd;
        if (end != from)
        {
            Context.Editor.AddWire(from, end);
        }
    }

    public override void AddOverlay(CanvasOverlayBuilder overlay)
    {
        if (preview is null)
        {
            return;
        }

        var target = preview.TargetNodeId is { } id ? Context.Editor.Document.FindNode(id) : null;
        overlay.SetLink(preview.Geometry.Path, target, preview.TargetSide);
    }

    private DiagramEditorLinkPreview Preview(CanvasPointerInput input, GeoPoint world) =>
        Context.Editor.PreviewLink(from, world, Context.Zoom, routing, input.HasAlt);
}
