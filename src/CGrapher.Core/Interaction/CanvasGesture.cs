using CGrapher.Core.Geometry;

namespace CGrapher.Core.Interaction;

/// <summary>One pointer gesture from press to release; world points are already converted from the screen.</summary>
internal abstract class CanvasGesture(CanvasGestureContext context)
{
    protected CanvasGestureContext Context { get; } = context;

    public abstract CanvasGestureKind Kind { get; }

    public abstract CanvasCursor Cursor { get; }

    /// <summary>True for presses that have not become a drag; the idle overlay (handles, hover ports) stays visible.</summary>
    public virtual bool IsPassive => false;

    public virtual bool ShowsCornerHandles => IsPassive;

    /// <summary>True once an outside change (undo, load, delete) invalidated the gesture; it is then dropped silently.</summary>
    public virtual bool IsStale => false;

    /// <summary>Applies a pointer move and returns the gesture that carries on, usually this one.</summary>
    public virtual CanvasGesture Move(CanvasPointerInput input, GeoPoint world) => this;

    public virtual void Release(CanvasPointerInput input, GeoPoint world)
    {
    }

    /// <summary>Escape or lost capture: undo the gesture's live changes.</summary>
    public virtual void Cancel()
    {
    }

    public virtual void AddOverlay(CanvasOverlayBuilder overlay)
    {
    }
}
