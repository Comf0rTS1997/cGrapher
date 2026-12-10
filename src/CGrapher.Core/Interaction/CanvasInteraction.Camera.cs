using CGrapher.Core.Camera;
using CGrapher.Core.Editing;
using CGrapher.Core.Settings;

namespace CGrapher.Core.Interaction;

public sealed partial class CanvasInteraction
{
    private const double InstantMs = 0;

    /// <summary>Ctrl (or pinch) zooms at the pointer, plain wheel pans or zooms per settings, Shift pans horizontally.</summary>
    public void PointerWheelChanged(CanvasWheelInput input)
    {
        pointer = input.Position;
        fitFollowsViewport = false;
        var scale = input.Mode == CanvasWheelDeltaMode.Line ? CameraMath.WheelLineHeight : 1;
        var (dx, dy) = (input.DeltaX * scale, input.DeltaY * scale);
        var shift = input.Modifiers.HasFlag(CanvasModifiers.Shift);
        if (input.Modifiers.HasFlag(CanvasModifiers.Control) || (settings.WheelMode == EditorWheelMode.Zoom && !shift))
        {
            animator.ZoomAt(input.Position, CameraMath.WheelZoomFactor(dy));
            Publish();
            return;
        }

        animator.Stop();
        if (shift && dx == 0)
        {
            (dx, dy) = (dy, 0);
        }

        camera.PanBy(-dx, -dy);
        CameraMoved();
        Publish();
    }

    /// <summary>Canvas size in DIPs; the first non-empty size fits the document instantly, and a read-only fit fits again.</summary>
    public void ViewportResized(double width, double height)
    {
        camera.SetViewportSize(width, height);
        if (fitPending && HasViewport)
        {
            fitPending = false;
            animator.FitTo(editor.ContentBounds, InstantMs);
            animator.Step(InstantMs);
        }
        else if (fitFollowsViewport && HasViewport)
        {
            animator.FitTo(editor.ContentBounds, CameraMath.FitDurationMs);
        }

        CameraMoved();
        Publish();
    }

    /// <summary>Advances camera animations and the nudge commit timer; returns true while more frames are needed.</summary>
    public bool Tick(double elapsedMs)
    {
        if (!double.IsFinite(elapsedMs) || elapsedMs < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(elapsedMs), elapsedMs, "Elapsed time must be a non-negative finite number.");
        }

        if (animator.IsRunning)
        {
            animator.Step(elapsedMs);
            CameraMoved();
        }

        AdvanceNudge(elapsedMs);
        ticking = NeedsTicks;
        Publish();
        return ticking;
    }

    private void AdvanceNudge(double elapsedMs)
    {
        if (nudgeIdleMs is not { } idle)
        {
            return;
        }

        idle += elapsedMs;
        if (idle < DiagramEditor.NudgeCommitDelayMs)
        {
            nudgeIdleMs = idle;
            return;
        }

        nudgeIdleMs = null;
        editor.CompleteNudge();
    }

    private void OnZoomRequested(object? sender, CanvasZoomRequestedEventArgs args)
    {
        fitFollowsViewport = IsReadOnly && args.Kind == CanvasZoomRequestKind.Fit;
        switch (args.Kind)
        {
            case CanvasZoomRequestKind.In:
                animator.ZoomStep(true);
                break;
            case CanvasZoomRequestKind.Out:
                animator.ZoomStep(false);
                break;
            case CanvasZoomRequestKind.Fit:
                animator.FitTo(editor.ContentBounds, CameraMath.FitDurationMs);
                break;
            case CanvasZoomRequestKind.FitSelection:
                animator.FitTo(editor.FitSelectionBounds, CameraMath.FitDurationMs);
                break;
            case CanvasZoomRequestKind.Reset:
                animator.ResetZoom();
                break;
            case CanvasZoomRequestKind.SetValue:
                animator.Stop();
                camera.SetZoom(args.Value);
                CameraMoved();
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(args), args.Kind, "Unknown zoom request.");
        }

        Publish();
    }

    private void OnEditorChanged(object? sender, DiagramEditorChangedEventArgs args)
    {
        if (args.DocumentReplaced)
        {
            ResetForDocument();
            return;
        }

        DropStaleGesture();
    }

    // A new or loaded document drops every transient state and is fitted, like the design's New and Open.
    private void ResetForDocument()
    {
        gesture = null;
        nudgeIdleMs = null;
        editingObjectId = null;
        cameraBeforeReadOnly = null;
        fitFollowsViewport = false;
        doubleClicks.Reset();
        ClosePicker();
        RefreshHover();
        Invalidate();
        if (!HasViewport)
        {
            fitPending = true;
            Publish();
            return;
        }

        var bounds = editor.ContentBounds;
        animator.FitTo(bounds, bounds is null ? CameraMath.NewDocumentDurationMs : CameraMath.FitDurationMs);
        Publish();
    }

    private void CameraMoved()
    {
        viewState.Zoom = camera.Zoom;
        if (pointer is { } screen)
        {
            viewState.CursorWorldPosition = camera.ScreenToWorld(screen);
        }

        Invalidate();
    }
}
