using CGrapher.Core.Geometry;

namespace CGrapher.Core.Interaction;

/// <summary>Drags a corner handle or a side of a node; Shift keeps the aspect ratio and Alt bypasses snapping.</summary>
internal sealed class CanvasGestureResize : CanvasGesture
{
    private readonly GeoSides sides;

    public CanvasGestureResize(CanvasGestureContext context, string nodeId, GeoSides sides, GeoPoint world)
        : base(context)
    {
        this.sides = sides;
        context.Editor.BeginResize(nodeId, sides, world);
    }

    public override CanvasGestureKind Kind => CanvasGestureKind.Resize;

    public override CanvasCursor Cursor => CursorFor(sides);

    public override bool ShowsCornerHandles => true;

    public override bool IsStale => !Context.Editor.IsGestureActive;

    public override CanvasGesture Move(CanvasPointerInput input, GeoPoint world)
    {
        Context.Editor.UpdateResize(world, input.HasShift, input.HasAlt);
        return this;
    }

    public override void Release(CanvasPointerInput input, GeoPoint world) => Context.Editor.EndResize();

    public override void Cancel() => Context.Editor.CancelResize();

    /// <summary>Resize cursor along the dragged axes, shared with the idle hover cursor.</summary>
    public static CanvasCursor CursorFor(GeoSides sides) => sides switch
    {
        GeoSides.West or GeoSides.East => CanvasCursor.ResizeWestEast,
        GeoSides.North or GeoSides.South => CanvasCursor.ResizeNorthSouth,
        GeoSides.North | GeoSides.West or GeoSides.South | GeoSides.East => CanvasCursor.ResizeNorthwestSoutheast,
        _ => CanvasCursor.ResizeNortheastSouthwest,
    };
}
