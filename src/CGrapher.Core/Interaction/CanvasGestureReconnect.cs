using CGrapher.Core.Editing;
using CGrapher.Core.Geometry;
using CGrapher.Core.HitTesting;
using CGrapher.Core.Model;
using CGrapher.Core.Routing;

namespace CGrapher.Core.Interaction;

/// <summary>Drags an end of the selected wire onto a node port or a loose point.</summary>
internal sealed class CanvasGestureReconnect : CanvasGesture
{
    private readonly string wireId;
    private readonly DiagramWireEndRole role;
    private readonly DiagramWireEnd fixedEnd;
    private readonly DiagramRouting routing;
    private readonly GeoPoint pressPoint;
    private DiagramEditorLinkPreview preview;
    private bool moved;

    public CanvasGestureReconnect(CanvasGestureContext context, string wireId, DiagramWireEndRole role, GeoPoint world)
        : base(context)
    {
        var wire = context.Editor.Document.GetWire(wireId);
        var terminals = WireRouter.ResolveTerminals(context.Editor.Document, wire);
        this.wireId = wireId;
        this.role = role;
        fixedEnd = wire.GetEnd(role == DiagramWireEndRole.To ? DiagramWireEndRole.From : DiagramWireEndRole.To);
        routing = wire.Routing;
        pressPoint = world;
        preview = Preview(role == DiagramWireEndRole.To ? terminals.End : terminals.Start);
    }

    public override CanvasGestureKind Kind => CanvasGestureKind.Reconnect;

    public override CanvasCursor Cursor => CanvasCursor.Crosshair;

    public override bool IsStale =>
        Context.Editor.Document.FindWire(wireId) is null
        || (fixedEnd.AttachedNodeId is { } nodeId && Context.Editor.Document.FindNode(nodeId) is null);

    public override CanvasGesture Move(CanvasPointerInput input, GeoPoint world)
    {
        moved |= Context.ScreenDistance(pressPoint, world) >= HitTestTolerances.DragSlop;
        if (moved)
        {
            preview = Preview(world);
        }

        return this;
    }

    // A click on an end handle changes nothing; only a drag re-attaches the end.
    public override void Release(CanvasPointerInput input, GeoPoint world)
    {
        if (!moved)
        {
            return;
        }

        preview = Preview(world);
        Context.Editor.ReconnectWireEnd(wireId, role, preview.ProposedEnd);
    }

    public override void AddOverlay(CanvasOverlayBuilder overlay)
    {
        var target = preview.TargetNodeId is { } id ? Context.Editor.Document.FindNode(id) : null;
        overlay.SetLink(preview.Geometry.Path, target, preview.TargetSide);
        overlay.SetGhostWire(wireId);
    }

    private DiagramEditorLinkPreview Preview(GeoPoint world) => Context.Editor.PreviewLink(fixedEnd, world, Context.Zoom, routing);
}
