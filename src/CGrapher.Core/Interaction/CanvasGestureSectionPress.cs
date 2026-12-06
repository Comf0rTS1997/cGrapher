using CGrapher.Core.Geometry;

namespace CGrapher.Core.Interaction;

/// <summary>Press on a section body: a click selects the section, a drag past the slop turns into a marquee.</summary>
internal sealed class CanvasGestureSectionPress(CanvasGestureContext context, string sectionId, GeoPoint start, bool toggle)
    : CanvasGesture(context)
{
    public override CanvasGestureKind Kind => CanvasGestureKind.SectionPress;

    public override CanvasCursor Cursor => CanvasCursor.Default;

    public override bool IsPassive => true;

    public override bool IsStale => Context.Editor.Document.FindNode(sectionId) is null;

    public override CanvasGesture Move(CanvasPointerInput input, GeoPoint world)
    {
        if (Context.ScreenDistance(start, world) <= input.DragSlop)
        {
            return this;
        }

        return new CanvasGestureMarquee(Context, start, toggle).Move(input, world);
    }

    public override void Release(CanvasPointerInput input, GeoPoint world)
    {
        if (toggle)
        {
            Context.Editor.ToggleSelection(sectionId);
            return;
        }

        Context.Editor.Select(sectionId);
    }
}
