using CGrapher.Core.Geometry;

namespace CGrapher.Core.Interaction;

/// <summary>Drags a corner handle; Shift keeps the aspect ratio and Alt bypasses snapping.</summary>
internal sealed class CanvasGestureResize : CanvasGesture
{
    private readonly GeoCorner corner;

    public CanvasGestureResize(CanvasGestureContext context, string nodeId, GeoCorner corner, GeoPoint world)
        : base(context)
    {
        this.corner = corner;
        context.Editor.BeginResize(nodeId, corner, world);
    }

    public override CanvasGestureKind Kind => CanvasGestureKind.Resize;

    public override CanvasCursor Cursor => CursorFor(corner);

    public override bool ShowsCornerHandles => true;

    public override bool IsStale => !Context.Editor.IsGestureActive;

    public override CanvasGesture Move(CanvasPointerInput input, GeoPoint world)
    {
        Context.Editor.UpdateResize(world, input.HasShift, input.HasAlt);
        return this;
    }

    public override void Release(CanvasPointerInput input, GeoPoint world) => Context.Editor.EndResize();

    public override void Cancel() => Context.Editor.CancelResize();

    /// <summary>Diagonal resize cursor of a corner, shared with the idle hover cursor.</summary>
    public static CanvasCursor CursorFor(GeoCorner corner) => corner is GeoCorner.NorthWest or GeoCorner.SouthEast
        ? CanvasCursor.ResizeNorthwestSoutheast
        : CanvasCursor.ResizeNortheastSouthwest;
}
