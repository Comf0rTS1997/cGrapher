using CGrapher.Core.Camera;
using CGrapher.Core.Geometry;
using CGrapher.Core.Interaction;
using CGrapher.Core.Model;

namespace CGrapher.App.Canvas;

internal sealed partial class CanvasBenchmark
{
    private const double FullZoom = 1;
    private const double HalfZoom = .5;
    private const double QuarterZoom = .25;

    // Pans sweep this fraction of the content size each way from its centre.
    private const double PanReachX = .25;
    private const double PanReachY = .15;
    private const double DragReachX = 400;
    private const double DragReachY = 200;
    private const double InputIntervalMs = 16;
    private const double PressGapMs = 1000;

    // A brisk hand pan: 24 screen pixels per frame is about 1,400 pixels a second at 60 frames a second.
    private const double SteadyPanPixelsPerFrame = 24;

    private CanvasBenchmarkSegment[] Segments()
    {
        var fit = FitZoom();
        var center = ContentCenter();
        return
        [
            CameraSegment("static @fit", _ => ZoomAt(fit, center)),
            CameraSegment("pan @fit", t => ZoomAt(fit, PanPoint(center, t))),
            CameraSegment("zoom fit -> 100%", t => ZoomAt(fit * Math.Pow(FullZoom / fit, t), center)),
            CameraSegment("pan @100%", t => ZoomAt(FullZoom, PanPoint(center, t))),
            CameraSegment("pan @50%", t => ZoomAt(HalfZoom, PanPoint(center, t))),
            CameraSegment("pan @25%", t => ZoomAt(QuarterZoom, PanPoint(center, t))),
            CameraSegment("zoom 100% -> fit", t => ZoomAt(FullZoom * Math.Pow(fit / FullZoom, t), center)),
            CameraSegment("static @100%", _ => ZoomAt(FullZoom, center)),
            CameraSegment("steady pan @100% (24 px/frame)", t => ZoomAt(FullZoom, SteadyPanPoint(center, FullZoom, t))),
            CameraSegment("steady pan @50% (24 px/frame)", t => ZoomAt(HalfZoom, SteadyPanPoint(center, HalfZoom, t))),
            CameraSegment("steady pan @fit (24 px/frame)", t => ZoomAt(fit, SteadyPanPoint(center, fit, t))),
            SelectAll("select all, static @fit", fit, center),
            SelectAll("select all, static @100%", FullZoom, center),
            Drag("drag shape @100%", FullZoom, center),
            Drag("drag shape @fit", fit, center),
        ];
    }

    private static CanvasBenchmarkSegment CameraSegment(string name, Action<double> step) => new(name, () => { }, step, () => { });

    private CanvasBenchmarkSegment SelectAll(string name, double zoom, GeoPoint center) => new(
        name,
        () =>
        {
            editor.SelectAll();
            ZoomAt(zoom, center);
        },
        _ => { },
        editor.ClearSelection);

    // Drags the visible shape nearest the centre through the canvas controller, so each frame pays the real move and redraw.
    private CanvasBenchmarkSegment Drag(string name, double zoom, GeoPoint center)
    {
        var start = default(GeoPoint);
        return new CanvasBenchmarkSegment(
            name,
            () =>
            {
                ZoomAt(zoom, center);
                start = camera.WorldToScreen(NearestShape(center).Center);
                inputClock += PressGapMs;
                interaction.PointerPressed(CanvasPointerButton.Left, Input(start));
            },
            t => interaction.PointerMoved(Input(start + new GeoPoint(DragReachX * t, DragReachY * t))),
            () =>
            {
                interaction.PointerReleased(Input(start + new GeoPoint(DragReachX, DragReachY)));
                editor.Undo();
                editor.ClearSelection();
            });
    }

    private CanvasPointerInput Input(GeoPoint screen)
    {
        inputClock += InputIntervalMs;
        return new CanvasPointerInput(screen, CanvasModifiers.None, inputClock);
    }

    private DiagramNode NearestShape(GeoPoint world) => editor.Document.Nodes
        .Where(node => !node.IsSection && camera.VisibleWorldBounds.Contains(node.Bounds))
        .MinBy(node => node.Center.DistanceTo(world))
        ?? throw new InvalidOperationException("No shape is visible to drag.");

    private GeoRect ContentBounds() => editor.ContentBounds ?? throw new InvalidOperationException("The benchmark diagram is empty.");

    private GeoPoint ContentCenter() => ContentBounds().Center;

    private double FitZoom() => CameraMath.FitZoom(ContentBounds(), camera.ViewportWidth, camera.ViewportHeight);

    private GeoPoint PanPoint(GeoPoint center, double t)
    {
        var bounds = ContentBounds();
        var swing = (2 * t) - 1;
        return center + new GeoPoint(bounds.Width * PanReachX * swing, bounds.Height * PanReachY * swing);
    }

    private GeoPoint SteadyPanPoint(GeoPoint center, double zoom, double t) =>
        center + new GeoPoint(t * (segmentFrames - 1) * SteadyPanPixelsPerFrame / zoom, 0);

    private void ZoomAt(double zoom, GeoPoint worldCenter) => camera.Set(zoom, camera.ViewportCenter - (worldCenter * zoom));
}
