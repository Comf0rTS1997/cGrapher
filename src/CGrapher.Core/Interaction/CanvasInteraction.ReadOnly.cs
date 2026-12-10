using CGrapher.Core.Geometry;

namespace CGrapher.Core.Interaction;

public sealed partial class CanvasInteraction
{
    // Camera when read-only began, put back when it ends; null before the first viewport or after a new document.
    private (double Zoom, GeoPoint Offset)? cameraBeforeReadOnly;

    // A read-only fit keeps the content fitted while the viewport settles, as when a window goes full screen, until the camera is moved by hand.
    private bool fitFollowsViewport;

    private bool IsReadOnly => viewState.IsReadOnly;

    // Either way every edit in progress ends first, so read-only never starts or ends in the middle of a gesture.
    private void ApplyReadOnly()
    {
        RequestLabelEditCommit();
        ClosePicker();
        CancelGesture();
        CompletePendingNudge();
        doubleClicks.Reset();
        fitFollowsViewport = false;
        if (IsReadOnly)
        {
            cameraBeforeReadOnly = HasViewport ? (camera.Zoom, camera.Offset) : null;
        }
        else
        {
            RestoreCameraBeforeReadOnly();
        }

        RefreshHover();
        Invalidate();
        Publish();
    }

    private void CompletePendingNudge()
    {
        if (nudgeIdleMs is null)
        {
            return;
        }

        nudgeIdleMs = null;
        editor.CompleteNudge();
    }

    // The offset is relative to the canvas corner, so the view comes back exactly once the viewport has its old size again.
    private void RestoreCameraBeforeReadOnly()
    {
        if (cameraBeforeReadOnly is not { } saved)
        {
            return;
        }

        cameraBeforeReadOnly = null;
        animator.Stop();
        camera.Set(saved.Zoom, saved.Offset);
        CameraMoved();
    }

    // Only the view keys work; everything else, Escape included, is left to the window.
    private bool HandleReadOnlyKey(CanvasKey key, CanvasModifiers modifiers)
    {
        if (modifiers.HasFlag(CanvasModifiers.Control))
        {
            return TryZoomKey(key);
        }

        if (key != CanvasKey.Number1 || !modifiers.HasFlag(CanvasModifiers.Shift))
        {
            return false;
        }

        viewState.RequestFit();
        return true;
    }
}
