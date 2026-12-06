namespace CGrapher.Core.Camera;

/// <summary>Kind of camera animation currently running.</summary>
public enum CameraAnimationKind
{
    /// <summary>Exponential zoom easing toward a target around an anchor.</summary>
    Zoom,

    /// <summary>Timed ease-out move to a zoom and centre.</summary>
    Tween,

    /// <summary>Decaying pan after a fling.</summary>
    Inertia,
}
