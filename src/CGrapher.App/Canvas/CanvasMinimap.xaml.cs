using CGrapher.Core.Camera;
using CGrapher.Core.Geometry;
using Microsoft.Graphics.Canvas.UI.Xaml;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;

namespace CGrapher.App.Canvas;

/// <summary>Overview in the bottom-right corner; pressing jumps the camera there and dragging pans it.</summary>
public sealed partial class CanvasMinimap : UserControl
{
    // The design slides the minimap up into place as it appears.
    private const double HiddenOffset = 8;

    private static readonly TimeSpan transitionDuration = TimeSpan.FromMilliseconds(200);

    private readonly CanvasSurfaceTransition transition;
    private CanvasMinimapRenderer? renderer;
    private CanvasColors? colors;
    private DispatcherQueueTimer? refreshTimer;
    private bool isShown = true;
    private bool dragging;

    public CanvasMinimap()
    {
        InitializeComponent();
        ProtectedCursor = InputSystemCursor.Create(InputSystemCursorShape.Hand);
        transition = new CanvasSurfaceTransition(Surface, SlideTransform, transitionDuration, HiddenOffset);
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    /// <summary>The user pressed the minimap: animate the camera to centre on this world point.</summary>
    public event EventHandler<GeoPoint>? JumpRequested;

    /// <summary>The user drags on the minimap: centre the camera on this world point now.</summary>
    public event EventHandler<GeoPoint>? DragRequested;

    internal void Attach(CanvasSceneIndex scene, CameraState camera)
    {
        // The renderer keeps this minimap's frozen drag transform, so it belongs to the control.
        renderer = new CanvasMinimapRenderer(scene, camera);
        renderer.ContentReady += OnContentReady;
    }

    internal void SetColors(CanvasColors themeColors)
    {
        colors = themeColors;
        Invalidate();
    }

    /// <summary>Requests a redraw; a hidden minimap skips drawing until it shows again.</summary>
    public void Invalidate()
    {
        if (isShown)
        {
            MapSurface.Invalidate();
        }
    }

    public void SetShown(bool shown, bool animate)
    {
        isShown = shown;
        Surface.IsHitTestVisible = shown;
        if (shown)
        {
            transition.Show(animate);
            MapSurface.Invalidate();
            return;
        }

        transition.Hide(animate);
    }

    /// <summary>Lifts the minimap and casts its shadow onto the canvas surface.</summary>
    public void CastShadowOn(UIElement receiver) => CanvasSurfaceChrome.CastShadow(Surface, receiver);

    // Win2D event handlers keep the control alive, so they are attached only while loaded.
    private void OnLoaded(object sender, RoutedEventArgs args)
    {
        MapSurface.Draw += OnMapDraw;
        MapSurface.Invalidate();
    }

    private void OnUnloaded(object sender, RoutedEventArgs args)
    {
        MapSurface.Draw -= OnMapDraw;
        refreshTimer?.Stop();
        renderer?.Release();
    }

    private void OnMapDraw(CanvasControl sender, CanvasDrawEventArgs args)
    {
        if (renderer is null || colors is null)
        {
            return;
        }

        renderer.Draw(args.DrawingSession, sender.Size, colors, dragging, sender.Dpi);
        if (renderer.IsContentStale)
        {
            refreshTimer ??= CreateRefreshTimer();
            refreshTimer.Start();
        }
    }

    // Content that changed faster than the minimap redraws it is caught up once the changes pause.
    private DispatcherQueueTimer CreateRefreshTimer()
    {
        var timer = DispatcherQueue.CreateTimer();
        timer.Interval = TimeSpan.FromMilliseconds(CanvasMinimapRenderer.ContentRefreshIntervalMs);
        timer.IsRepeating = false;
        timer.Tick += OnRefreshTimerTick;
        return timer;
    }

    private void OnRefreshTimerTick(DispatcherQueueTimer sender, object args)
    {
        Invalidate();
    }

    private void OnContentReady(object? sender, EventArgs args)
    {
        Invalidate();
    }

    private void OnPointerPressed(object sender, PointerRoutedEventArgs args)
    {
        if (renderer?.ToWorld(args.GetCurrentPoint(MapSurface).Position) is not { } world)
        {
            return;
        }

        Surface.CapturePointer(args.Pointer);
        dragging = true;
        JumpRequested?.Invoke(this, world);
        args.Handled = true;
    }

    private void OnPointerMoved(object sender, PointerRoutedEventArgs args)
    {
        if (!dragging || renderer?.ToWorld(args.GetCurrentPoint(MapSurface).Position) is not { } world)
        {
            return;
        }

        DragRequested?.Invoke(this, world);
        args.Handled = true;
    }

    private void OnPointerReleased(object sender, PointerRoutedEventArgs args)
    {
        Surface.ReleasePointerCapture(args.Pointer);
        EndDrag();
    }

    private void OnPointerCaptureLost(object sender, PointerRoutedEventArgs args)
    {
        EndDrag();
    }

    private void EndDrag()
    {
        if (!dragging)
        {
            return;
        }

        dragging = false;
        MapSurface.Invalidate();
    }
}
