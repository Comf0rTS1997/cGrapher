using CGrapher.Core.Geometry;

namespace CGrapher.Core.Interaction;

/// <summary>Drags the camera and flings it into inertia when released while still moving.</summary>
internal sealed class CanvasGesturePan : CanvasGesture
{
    private GeoPoint last;

    public CanvasGesturePan(CanvasGestureContext context, CanvasPointerInput press)
        : base(context)
    {
        last = press.Position;
        context.PanTracker.Begin(press.TimestampMs);
    }

    public override CanvasGestureKind Kind => CanvasGestureKind.Pan;

    public override CanvasCursor Cursor => CanvasCursor.Grabbing;

    public override CanvasGesture Move(CanvasPointerInput input, GeoPoint world)
    {
        var delta = input.Position - last;
        Context.Camera.PanBy(delta.X, delta.Y);
        Context.PanTracker.Track(delta, input.TimestampMs);
        last = input.Position;
        return this;
    }

    public override void Release(CanvasPointerInput input, GeoPoint world) =>
        Context.Animator.StartInertia(Context.PanTracker.ReleaseVelocity(input.TimestampMs));
}
