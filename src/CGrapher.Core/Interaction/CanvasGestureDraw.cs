using CGrapher.Core.Geometry;
using CGrapher.Core.Model;

namespace CGrapher.Core.Interaction;

/// <summary>Draws a shape or section; Shift keeps it square, Alt bypasses snapping, a click places the default size.</summary>
internal sealed class CanvasGestureDraw : CanvasGesture
{
    private readonly DiagramNodeKind kind;
    private GeoRect? preview;

    public CanvasGestureDraw(CanvasGestureContext context, DiagramNodeKind kind, GeoPoint world)
        : base(context)
    {
        this.kind = kind;
        context.Editor.BeginDraw(kind, world);
    }

    public override CanvasGestureKind Kind => CanvasGestureKind.Draw;

    public override CanvasCursor Cursor => CanvasCursor.Crosshair;

    public override bool IsStale => !Context.Editor.IsGestureActive;

    public override CanvasGesture Move(CanvasPointerInput input, GeoPoint world)
    {
        preview = Context.Editor.UpdateDraw(world, input.HasShift, input.HasAlt);
        return this;
    }

    public override void Release(CanvasPointerInput input, GeoPoint world) =>
        Context.Host.CompleteDraw(Context.Editor.EndDraw(Context.Zoom));

    public override void Cancel() => Context.Editor.CancelDraw();

    public override void AddOverlay(CanvasOverlayBuilder overlay)
    {
        if (preview is { } bounds)
        {
            overlay.SetDraft(kind, bounds);
        }
    }
}
