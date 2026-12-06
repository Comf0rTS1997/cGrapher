using CGrapher.Core.Geometry;

namespace CGrapher.Core.Interaction;

/// <summary>Rubber-band selection: shapes by overlap, sections only when fully enclosed; additive keeps the old selection.</summary>
internal sealed class CanvasGestureMarquee : CanvasGesture
{
    private readonly GeoPoint start;
    private GeoRect? bounds;

    public CanvasGestureMarquee(CanvasGestureContext context, GeoPoint world, bool additive)
        : base(context)
    {
        start = world;
        context.Editor.BeginMarquee(additive);
    }

    public override CanvasGestureKind Kind => CanvasGestureKind.Marquee;

    public override CanvasCursor Cursor => CanvasCursor.Default;

    public override bool IsStale => !Context.Editor.IsGestureActive;

    // A tap that rolls within the device's slop selects nothing it merely brushed.
    public override CanvasGesture Move(CanvasPointerInput input, GeoPoint world)
    {
        if (bounds is null && Context.ScreenDistance(start, world) <= input.DragSlop)
        {
            return this;
        }

        var rect = GeoRect.FromCorners(start, world);
        bounds = rect;
        Context.Editor.UpdateMarquee(rect);
        return this;
    }

    public override void Release(CanvasPointerInput input, GeoPoint world) => Context.Editor.EndMarquee();

    // The design keeps whatever the marquee had caught when it is cancelled.
    public override void Cancel() => Context.Editor.EndMarquee();

    public override void AddOverlay(CanvasOverlayBuilder overlay)
    {
        if (bounds is { } rect)
        {
            overlay.SetMarquee(rect);
        }
    }
}
