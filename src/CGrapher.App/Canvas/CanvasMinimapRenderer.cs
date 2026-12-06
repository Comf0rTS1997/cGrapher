using System.Diagnostics;
using System.Numerics;
using System.Runtime.ExceptionServices;
using CGrapher.Core.Camera;
using CGrapher.Core.Geometry;
using CGrapher.Core.Model;
using Microsoft.Graphics.Canvas;
using Microsoft.UI;
using Windows.Foundation;

namespace CGrapher.App.Canvas;

/// <summary>Overview of the whole document and the visible area, as in the design's drawMinimap; the document part is a bitmap rasterized off the UI thread.</summary>
internal sealed class CanvasMinimapRenderer(CanvasSceneIndex scene, CameraState camera)
{
    /// <summary>While the content keeps changing, as during a drag, the document part is redrawn at most this often.</summary>
    public const double ContentRefreshIntervalMs = 200;

    // Keeps the fitted content clear of the minimap's rounded edges.
    private const double FitMargin = 16;
    private const double SectionFillOpacity = .7;
    private const double SectionStrokeOpacity = .35;
    private const double WireOpacity = .7;
    private const double MinShapeSize = 2;
    private const double MinTextHeight = 1.5;
    private const int NoRevision = -1;

    // Text has no outline to shrink, so a thin bar stands in for its line of text.
    private const double TextHeightRatio = .3;
    private const float ViewportStrokeWidth = 1.5f;
    private const double ViewportFillOpacity = .1;

    private MinimapTransform? transform;
    private CanvasRenderTarget? content;
    private MinimapTransform contentTransform;
    private CanvasColors? contentColors;
    private int contentRevision = NoRevision;
    private long contentDrawnAt;
    private Task? rendering;
    private RenderFailure? renderFailure;

    /// <summary>A redraw of the document part finished; draw the minimap again to show it.</summary>
    public event EventHandler? ContentReady;

    /// <summary>True when the last draw showed document content older than the document; draw again after <see cref="ContentRefreshIntervalMs"/>.</summary>
    public bool IsContentStale { get; private set; }

    /// <summary>Draws the overview; a frozen transform keeps the map still while the user drags the viewport.</summary>
    public void Draw(CanvasDrawingSession session, Size size, CanvasColors colors, bool freeze, float dpi)
    {
        if (Interlocked.Exchange(ref renderFailure, null) is { } failure)
        {
            ThrowUnlessStale(failure, session.Device);
        }

        session.Clear(Colors.Transparent);
        var viewport = camera.VisibleWorldBounds;
        if (!freeze || transform is null)
        {
            transform = Fit(size, viewport);
        }

        if (transform is not { } map)
        {
            return;
        }

        DrawContent(session, size, colors, dpi, map);
        var rect = map.ToScreen(viewport);
        session.FillRectangle(rect, CanvasColors.WithOpacity(colors.Accent, ViewportFillOpacity));
        session.DrawRectangle(rect, colors.Accent, ViewportStrokeWidth);
    }

    /// <summary>World point under a minimap point, or null before the first draw.</summary>
    public GeoPoint? ToWorld(Point point) => transform?.ToWorld(point);

    /// <summary>Drops the cached content, for example when the drawing device goes away.</summary>
    public void Release()
    {
        content?.Dispose();
        content = null;
        contentRevision = NoRevision;
    }

    // The cached bitmap is fitted to the content alone; when the viewport widens the map, the bitmap is drawn scaled into place.
    private void DrawContent(CanvasDrawingSession session, Size size, CanvasColors colors, float dpi, MinimapTransform map)
    {
        if (scene.ContentBounds is not { } bounds || Fit(size, bounds) is not { } fitted)
        {
            IsContentStale = false;
            return;
        }

        RefreshContent(session.Device, size, colors, dpi, fitted);
        if (content is null)
        {
            return;
        }

        var area = new Rect(new Point(), content.Size);
        var world = GeoRect.FromCorners(contentTransform.ToWorld(new Point(area.Left, area.Top)), contentTransform.ToWorld(new Point(area.Right, area.Bottom)));
        session.DrawImage(content, map.ToScreen(world), area);
    }

    private void RefreshContent(CanvasDevice device, Size size, CanvasColors colors, float dpi, MinimapTransform fitted)
    {
        var reshaped = content is null || content.Device != device || content.Size != size || content.Dpi != dpi || colors != contentColors;
        var changed = reshaped || scene.Revision != contentRevision || fitted != contentTransform;
        var due = reshaped || Stopwatch.GetElapsedTime(contentDrawnAt).TotalMilliseconds >= ContentRefreshIntervalMs;
        IsContentStale = changed;
        if (!changed || !due || rendering is not null)
        {
            return;
        }

        rendering = RenderAsync(Capture(fitted, colors), device, size, dpi, (fitted, colors, scene.Revision));
    }

    private async Task RenderAsync(CanvasMinimapContent capture, CanvasDevice device, Size size, float dpi, (MinimapTransform Transform, CanvasColors Colors, int Revision) source)
    {
        contentDrawnAt = Stopwatch.GetTimestamp();
        try
        {
            var bitmap = await Task.Run(() => capture.Render(device, size, dpi));
            content?.Dispose();
            content = bitmap;
            (contentTransform, contentColors, contentRevision) = source;
        }
        catch (Exception exception)
        {
            // The failure is raised by the next draw on the UI thread, which knows whether the device it happened on is still current.
            renderFailure = new RenderFailure(ExceptionDispatchInfo.Capture(exception), device);
        }
        finally
        {
            rendering = null;
        }

        ContentReady?.Invoke(this, EventArgs.Empty);
    }

    // A worker failure on the session's device fails this draw, where the canvas recovers a lost device; one on a device since replaced is stale, so the content is drawn again instead.
    private void ThrowUnlessStale(RenderFailure failure, CanvasDevice current)
    {
        if (failure.Device == current)
        {
            failure.Error.Throw();
        }

        Trace.TraceWarning($"Minimap content failed on a replaced drawing device and is drawn again: {failure.Error.SourceException}");
        Release();
    }

    private MinimapTransform? Fit(Size size, GeoRect viewport)
    {
        var bounds = scene.ContentBounds is { } contentBounds ? CanvasPathGeometry.Union(contentBounds, viewport) : viewport;
        if (bounds.Width <= 0 || bounds.Height <= 0 || size.Width <= FitMargin || size.Height <= FitMargin)
        {
            return null;
        }

        var scale = Math.Min((size.Width - FitMargin) / bounds.Width, (size.Height - FitMargin) / bounds.Height);
        var offsetX = ((size.Width - (bounds.Width * scale)) * CanvasRatios.Half) - (bounds.X * scale);
        var offsetY = ((size.Height - (bounds.Height * scale)) * CanvasRatios.Half) - (bounds.Y * scale);
        return new MinimapTransform(scale, offsetX, offsetY);
    }

    // Sections, wires as straight lines between their ends, then shapes cut to their sections' boxes.
    private CanvasMinimapContent Capture(MinimapTransform map, CanvasColors colors)
    {
        var capture = new CanvasMinimapContent();
        foreach (var section in scene.SectionsByDepth)
        {
            var swatch = colors.Swatch(section.Color);
            capture.AddSection(map.ToScreen(section.Bounds), CanvasColors.WithOpacity(CanvasColors.FromRgb(swatch.Fill), SectionFillOpacity), CanvasColors.WithOpacity(CanvasColors.FromRgb(swatch.Stroke), SectionStrokeOpacity));
        }

        foreach (var entry in scene.Spatial.Wires)
        {
            var terminals = entry.Geometry.Terminals;
            capture.AddWire(map.ToScreen(terminals.Start), map.ToScreen(terminals.End), CanvasColors.WithOpacity(CanvasColors.FromRgb(colors.Swatch(entry.Wire.Color).Stroke), WireOpacity));
        }

        foreach (var node in scene.Document.Nodes)
        {
            if (!node.IsSection)
            {
                CaptureShape(capture, node, map, colors);
            }
        }

        return capture;
    }

    // At this scale the section's box is clip enough; its rounded corners are a pixel or two.
    private void CaptureShape(CanvasMinimapContent capture, DiagramNode node, MinimapTransform map, CanvasColors colors)
    {
        var isText = node.Kind == DiagramNodeKind.Text;
        var drawn = isText ? node.Bounds with { Height = node.Height * TextHeightRatio } : node.Bounds;
        if (scene.ClipOf(node).VisiblePart(drawn) is not { } visible)
        {
            return;
        }

        var swatch = colors.Swatch(node.Color);
        var stroke = CanvasColors.FromRgb(swatch.Stroke);
        var origin = map.ToScreen(visible.TopLeft);
        var width = Math.Max(MinShapeSize, visible.Width * map.Scale);
        if (isText)
        {
            capture.AddShape(new Rect(origin.X, origin.Y, width, Math.Max(MinTextHeight, visible.Height * map.Scale)), stroke, null);
            return;
        }

        capture.AddShape(new Rect(origin.X, origin.Y, width, Math.Max(MinShapeSize, visible.Height * map.Scale)), CanvasColors.FromRgb(swatch.Fill), stroke);
    }

    private sealed record RenderFailure(ExceptionDispatchInfo Error, CanvasDevice Device);

    private readonly record struct MinimapTransform(double Scale, double OffsetX, double OffsetY)
    {
        public Vector2 ToScreen(GeoPoint world) => new((float)((world.X * Scale) + OffsetX), (float)((world.Y * Scale) + OffsetY));

        public Rect ToScreen(GeoRect world) => new((world.X * Scale) + OffsetX, (world.Y * Scale) + OffsetY, world.Width * Scale, world.Height * Scale);

        public GeoPoint ToWorld(Point point) => new((point.X - OffsetX) / Scale, (point.Y - OffsetY) / Scale);
    }
}
