using CGrapher.Core.Geometry;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml.Input;

namespace CGrapher.App.Canvas;

public sealed partial class CanvasView
{
    // Fingers are tracked even while one of them drives a gesture, so a second finger can turn it into a pinch.
    private readonly CanvasPinchTracker pinch = new();

    // A second finger turns the touch into a pinch, so whatever the first finger started is cancelled as with Escape.
    private bool TryBeginPinch(Pointer pointer, PointerPoint point, GeoPoint position)
    {
        var ownsGesture = gesturePointerId is not { } active || pinch.Tracks(active);
        if (point.PointerDeviceType != PointerDeviceType.Touch || !ownsGesture || !pinch.Add(point.PointerId, position))
        {
            return false;
        }

        SurfaceHost.CapturePointer(pointer);
        animator.Stop();
        if (gesturePointerId is not null)
        {
            gesturePointerId = null;
            interaction?.PointerCanceled();
        }

        return true;
    }

    // Pinching drives the camera directly, like the minimap drag, keeping the world point between the fingers under them.
    private void ApplyPinch(CanvasPinchStep step)
    {
        camera.PanBy(step.Pan.X, step.Pan.Y);
        camera.ZoomAt(step.Center, step.Zoom);
        viewState.Zoom = camera.Zoom;
        InvalidateScene();
        labelEditor.UpdatePosition();
    }
}
