using CGrapher.Core.Camera;
using CGrapher.Core.Editing;
using CGrapher.Core.Geometry;

namespace CGrapher.Core.Interaction;

/// <summary>Services shared by every gesture of one canvas.</summary>
internal sealed class CanvasGestureContext(DiagramEditor editor, CameraState camera, CameraAnimator animator, CameraPanTracker panTracker, ICanvasGestureHost host)
{
    public DiagramEditor Editor { get; } = editor;

    public CameraState Camera { get; } = camera;

    public CameraAnimator Animator { get; } = animator;

    public CameraPanTracker PanTracker { get; } = panTracker;

    public ICanvasGestureHost Host { get; } = host;

    public double Zoom => Camera.Zoom;

    /// <summary>On-screen distance between two world points.</summary>
    public double ScreenDistance(GeoPoint a, GeoPoint b) => a.DistanceTo(b) * Camera.Zoom;
}
