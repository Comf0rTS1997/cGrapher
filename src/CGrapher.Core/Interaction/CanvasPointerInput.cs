using CGrapher.Core.Geometry;
using CGrapher.Core.HitTesting;

namespace CGrapher.Core.Interaction;

/// <summary>Pointer event at a canvas-local screen point (DIPs) with a monotonic timestamp in milliseconds.</summary>
public readonly record struct CanvasPointerInput(GeoPoint Position, CanvasModifiers Modifiers, double TimestampMs)
{
    /// <summary>Device behind the event; mouse unless the UI says otherwise.</summary>
    public CanvasPointerDevice Device { get; init; }

    public bool HasShift => Modifiers.HasFlag(CanvasModifiers.Shift);

    public bool HasAlt => Modifiers.HasFlag(CanvasModifiers.Alt);

    /// <summary>Shift or Ctrl, the modifiers that toggle selection and make marquees additive.</summary>
    public bool HasToggleModifier => Modifiers.HasFlag(CanvasModifiers.Shift) || Modifiers.HasFlag(CanvasModifiers.Control);

    public bool IsTouch => Device == CanvasPointerDevice.Touch;

    /// <summary>Screen DIPs a press may travel and still be a tap; a finger gets half the touch box, so a roll while double tapping drags nothing.</summary>
    public double DragSlop => IsTouch ? Math.Max(HitTestTolerances.DragSlop, CanvasDoubleClickLimits.TouchBoxSize / 2) : HitTestTolerances.DragSlop;
}
