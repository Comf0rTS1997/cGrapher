using CGrapher.Core.Editing;
using CGrapher.Core.Geometry;
using CGrapher.Core.HitTesting;
using CGrapher.Core.Model;

namespace CGrapher.Core.Interaction;

/// <summary>Drags a new wire out of a node: release on a node connects, release on empty canvas opens the shape picker.</summary>
internal sealed class CanvasGestureConnect : CanvasGesture
{
    private readonly DiagramWireEnd.Attached from;
    private readonly GeoPoint start;
    private readonly DiagramRouting routing;
    private DiagramEditorLinkPreview preview;

    public CanvasGestureConnect(CanvasGestureContext context, DiagramWireEnd.Attached from, GeoPoint world)
        : base(context)
    {
        this.from = from;
        start = world;
        routing = context.Editor.Settings.DefaultWireRouting;
        preview = Preview(world, bypassSnapping: true);
    }

    public override CanvasGestureKind Kind => CanvasGestureKind.Connect;

    public override CanvasCursor Cursor => CanvasCursor.Crosshair;

    public override bool IsStale => Context.Editor.Document.FindNode(from.NodeId) is null;

    public override CanvasGesture Move(CanvasPointerInput input, GeoPoint world)
    {
        preview = Preview(world, input.HasAlt);
        return this;
    }

    // The drop point is the snapped loose end, so "No shape" leaves the wire where the preview showed it.
    public override void Release(CanvasPointerInput input, GeoPoint world)
    {
        preview = Preview(world, input.HasAlt);
        if (preview.TargetNodeId is not null)
        {
            Context.Editor.AddWire(from, preview.ProposedEnd);
            return;
        }

        if (Context.ScreenDistance(start, world) >= HitTestTolerances.NewWireEndMinDrag && preview.ProposedEnd is DiagramWireEnd.Loose drop)
        {
            Context.Host.OpenPicker(new CanvasPendingLink(from, drop.Point, preview.Geometry), input.Position);
        }
    }

    public override void AddOverlay(CanvasOverlayBuilder overlay)
    {
        var target = preview.TargetNodeId is { } id ? Context.Editor.Document.FindNode(id) : null;
        overlay.SetLink(preview.Geometry.Path, target, preview.TargetSide);
    }

    private DiagramEditorLinkPreview Preview(GeoPoint world, bool bypassSnapping) =>
        Context.Editor.PreviewLink(from, world, Context.Zoom, routing, bypassSnapping);
}
