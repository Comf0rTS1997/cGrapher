using System.Diagnostics;
using CGrapher.App.Common;
using CGrapher.Core.Camera;
using CGrapher.Core.Editing;
using CGrapher.Core.Interaction;
using CGrapher.Core.Settings;
using Microsoft.Graphics.Canvas;
using Windows.Foundation;

namespace CGrapher.App.Canvas;

/// <summary>Renders scripted camera paths offscreen through the real renderer, minimap and canvas controller, timing every frame.</summary>
internal sealed partial class CanvasBenchmark
{
    // The minimap's size from the app theme (CgMinimapWidth x CgMinimapHeight).
    private const float MinimapWidth = 208;
    private const float MinimapHeight = 136;
    private const double DoubleClickMs = 500;
    private const double DoubleClickBox = 4;
    private const int ImageWaitStepMs = 50;
    private const int ImageWaitLimitMs = 10_000;
    private const int GpuProbeSize = 1;

    private readonly DiagramEditor editor;
    private readonly CanvasColors colors;
    private readonly float dpi;
    private readonly CameraState camera = new();
    private readonly CanvasViewState viewState = new();
    private readonly CanvasSceneIndex scene;
    private readonly CanvasDeviceResources resources;
    private readonly CanvasRenderer renderer;
    private readonly CanvasMinimapRenderer minimap;
    private readonly CanvasInteraction interaction;
    private readonly CanvasRenderTarget target;
    private readonly CanvasRenderTarget minimapTarget;
    private double inputClock;
    private int segmentFrames;

    public CanvasBenchmark(DiagramEditor editor, CanvasColors colors, AppTextFont textFont, Size viewport, float dpi)
    {
        this.editor = editor;
        this.colors = colors;
        this.dpi = dpi;
        resources = new CanvasDeviceResources(textFont);
        scene = new CanvasSceneIndex(editor);
        renderer = new CanvasRenderer(scene, resources);
        renderer.Attach();
        minimap = new CanvasMinimapRenderer(scene, camera);
        var limits = new CanvasDoubleClickLimits(DoubleClickMs, DoubleClickBox, DoubleClickBox);
        interaction = new CanvasInteraction(editor, viewState, camera, new CameraAnimator(camera), new CameraPanTracker(), resources.Text, limits);
        var device = CanvasDevice.GetSharedDevice();
        target = new CanvasRenderTarget(device, (float)viewport.Width, (float)viewport.Height, dpi);
        minimapTarget = new CanvasRenderTarget(device, MinimapWidth, MinimapHeight, dpi);
        editor.Changed += OnEditorChanged;
        interaction.ViewportResized(viewport.Width, viewport.Height);
    }

    /// <summary>Times the cold first frame, warms every cache and image, then runs each segment for the given number of frames.</summary>
    public async Task<IReadOnlyList<CanvasBenchmarkTimings>> RunAsync(int framesPerSegment)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(framesPerSegment, 1);
        var segments = Segments();
        var cold = new CanvasBenchmarkTimings("cold first frame @fit (after open)");
        ZoomAt(FitZoom(), ContentCenter());
        RenderFrame(cold, 0);
        foreach (var segment in segments)
        {
            await RunSegmentAsync(segment, new CanvasBenchmarkTimings(segment.Name), 1);
        }

        await WaitForImagesAsync();
        var results = new List<CanvasBenchmarkTimings> { cold };
        foreach (var segment in segments)
        {
            var timings = new CanvasBenchmarkTimings(segment.Name);
            await RunSegmentAsync(segment, timings, framesPerSegment);
            results.Add(timings);
        }

        return results;
    }

    // Yielding between frames lets work queued on the UI thread run, as between real frames.
    private async Task RunSegmentAsync(CanvasBenchmarkSegment segment, CanvasBenchmarkTimings timings, int frameCount)
    {
        segmentFrames = frameCount;
        segment.Begin();
        for (var frame = 0; frame < frameCount; frame++)
        {
            var progress = frameCount == 1 ? 0 : (double)frame / (frameCount - 1);
            var start = Stopwatch.GetTimestamp();
            segment.Step(progress);
            RenderFrame(timings, Stopwatch.GetElapsedTime(start).TotalMilliseconds);
            await Task.Yield();
        }

        segment.End();
    }

    // What one CanvasControl draw does, then the minimap redraw every camera or content change triggers, then a pixel read that waits for the GPU.
    private void RenderFrame(CanvasBenchmarkTimings timings, double inputMs)
    {
        var start = Stopwatch.GetTimestamp();
        var frame = new CanvasFrame(camera, interaction.GetOverlay(), colors, scene.SectionsByDepth, editor.SelectedIds, true, dpi, editor.Settings.TextMetrics);
        double drawMs;
        using (var session = target.CreateDrawingSession())
        {
            renderer.Draw(session, frame);
            drawMs = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        }

        var flushMs = Stopwatch.GetElapsedTime(start).TotalMilliseconds - drawMs;
        var minimapStart = Stopwatch.GetTimestamp();
        using (var session = minimapTarget.CreateDrawingSession())
        {
            minimap.Draw(session, minimapTarget.Size, colors, false, dpi);
        }

        var minimapMs = Stopwatch.GetElapsedTime(minimapStart).TotalMilliseconds;
        var gpuStart = Stopwatch.GetTimestamp();
        _ = target.GetPixelColors(0, 0, GpuProbeSize, GpuProbeSize);
        timings.Add(inputMs, drawMs, flushMs, minimapMs, Stopwatch.GetElapsedTime(gpuStart).TotalMilliseconds);
    }

    /// <summary>Writes the canvas drawn fully zoomed out and at 100 % around the content centre as PNGs, to check what the benchmark drew.</summary>
    public async Task CaptureAsync(string fitPath, string fullZoomPath)
    {
        await CaptureAtAsync(FitZoom(), fitPath);
        await CaptureAtAsync(FullZoom, fullZoomPath);
    }

    private async Task CaptureAtAsync(double zoom, string path)
    {
        ZoomAt(zoom, ContentCenter());
        RenderFrame(new CanvasBenchmarkTimings(path), 0);
        await WaitForImagesAsync();
        RenderFrame(new CanvasBenchmarkTimings(path), 0);
        await using var file = File.Create(path);
        await target.SaveAsync(file.AsRandomAccessStream(), CanvasBitmapFileFormat.Png);
    }

    private async Task WaitForImagesAsync()
    {
        for (var waited = 0; resources.Images.IsLoading && waited < ImageWaitLimitMs; waited += ImageWaitStepMs)
        {
            await Task.Delay(ImageWaitStepMs);
        }
    }

    // The same cache upkeep the canvas view does on every editor change.
    private void OnEditorChanged(object? sender, DiagramEditorChangedEventArgs args)
    {
        if (args.ContentChanged || args.DocumentReplaced)
        {
            scene.Invalidate();
        }

        if (args.DocumentReplaced)
        {
            resources.ForgetDocument();
        }

        if (args.ContentChanged)
        {
            resources.PruneIfOversized(editor.Document);
        }
    }
}
