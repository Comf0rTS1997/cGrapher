using System.Diagnostics;
using CGrapher.Core.Camera;
using CGrapher.Core.Geometry;
using CGrapher.Core.Interaction;
using Microsoft.Graphics.Canvas.UI.Xaml;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;

namespace CGrapher.App.Canvas;

public sealed partial class CanvasView
{
    // Long frame gaps (a stall, a hidden window) are clamped so animations do not jump, as in the design.
    private const double MaxFrameMs = 48;

    private readonly Stopwatch frameClock = new();
    private bool ticking;
    private TaskCompletionSource? idle;

    /// <summary>Completes once camera animations and pending nudges have finished, for example before a snapshot.</summary>
    public Task WaitForIdleAsync()
    {
        if (!ticking)
        {
            return Task.CompletedTask;
        }

        idle ??= new TaskCompletionSource();
        return idle.Task;
    }

    private void Subscribe(CanvasInteraction source)
    {
        source.RedrawRequested += OnRedrawRequested;
        source.TickRequested += OnTickRequested;
        source.CursorChanged += OnCursorChanged;
        source.ShapePickerRequested += OnShapePickerRequested;
        source.ShapePickerClosed += OnShapePickerClosed;
        source.ContextMenuRequested += OnContextMenuRequested;
        source.LabelEditRequested += OnLabelEditRequested;
        source.LabelEditCommitRequested += OnLabelEditCommitRequested;
        source.FocusRequested += OnFocusRequested;
    }

    private void Unsubscribe(CanvasInteraction source)
    {
        source.RedrawRequested -= OnRedrawRequested;
        source.TickRequested -= OnTickRequested;
        source.CursorChanged -= OnCursorChanged;
        source.ShapePickerRequested -= OnShapePickerRequested;
        source.ShapePickerClosed -= OnShapePickerClosed;
        source.ContextMenuRequested -= OnContextMenuRequested;
        source.LabelEditRequested -= OnLabelEditRequested;
        source.LabelEditCommitRequested -= OnLabelEditCommitRequested;
        source.FocusRequested -= OnFocusRequested;
    }

    private void OnSurfaceDraw(CanvasControl sender, CanvasDrawEventArgs args)
    {
        var frame = new CanvasFrame(
            camera,
            interaction?.GetOverlay(),
            colors,
            scene.SectionsByDepth,
            editor.SelectedIds,
            settings.ShowCanvasDots,
            sender.Dpi,
            settings.TextMetrics);
        renderer.Draw(args.DrawingSession, frame);
    }

    private void OnRedrawRequested(object? sender, EventArgs args)
    {
        InvalidateScene();
        labelEditor.UpdatePosition();
    }

    private void OnTickRequested(object? sender, EventArgs args)
    {
        StartTicking();
    }

    private void OnCursorChanged(object? sender, EventArgs args)
    {
        if (interaction is not null)
        {
            SurfaceHost.SetCursor(interaction.Cursor);
        }
    }

    private void OnFocusRequested(object? sender, EventArgs args)
    {
        FocusSurface(FocusState.Pointer);
    }

    private void StartTicking()
    {
        if (ticking)
        {
            return;
        }

        ticking = true;
        frameClock.Restart();
        CompositionTarget.Rendering += OnRendering;
    }

    private void StopTicking()
    {
        if (!ticking)
        {
            return;
        }

        ticking = false;
        frameClock.Stop();
        CompositionTarget.Rendering -= OnRendering;
        idle?.TrySetResult();
        idle = null;
    }

    // Drives camera animations and the nudge commit timer until the interaction needs no more frames.
    private void OnRendering(object? sender, object args)
    {
        var elapsed = Math.Min(frameClock.Elapsed.TotalMilliseconds, MaxFrameMs);
        frameClock.Restart();
        if (interaction is null || !interaction.Tick(elapsed))
        {
            StopTicking();
        }
    }

    private void OnMinimapJumpRequested(object? sender, GeoPoint world)
    {
        animator.AnimateTo(camera.Zoom, world, CameraMath.MinimapJumpDurationMs);
        StartTicking();
    }

    // Dragging on the minimap follows the pointer exactly, cancelling any camera animation.
    private void OnMinimapDragRequested(object? sender, GeoPoint world)
    {
        animator.Stop();
        camera.CenterOn(world);
        InvalidateScene();
        labelEditor.UpdatePosition();
    }
}
