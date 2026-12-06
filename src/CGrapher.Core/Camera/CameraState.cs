using CGrapher.Core.Geometry;

namespace CGrapher.Core.Camera;

/// <summary>Canvas camera: screen = world * Zoom + Offset, with screen coordinates relative to the canvas.</summary>
public sealed class CameraState
{
    private const double DefaultZoom = 1;

    public double Zoom { get; private set; } = DefaultZoom;

    public GeoPoint Offset { get; private set; }

    public double ViewportWidth { get; private set; }

    public double ViewportHeight { get; private set; }

    public GeoPoint ViewportCenter => new(ViewportWidth / 2, ViewportHeight / 2);

    /// <summary>World point at the centre of the viewport.</summary>
    public GeoPoint CenterWorld => ScreenToWorld(ViewportCenter);

    public GeoRect VisibleWorldBounds => new(-Offset.X / Zoom, -Offset.Y / Zoom, ViewportWidth / Zoom, ViewportHeight / Zoom);

    public void SetViewportSize(double width, double height)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(width);
        ArgumentOutOfRangeException.ThrowIfNegative(height);
        ViewportWidth = width;
        ViewportHeight = height;
    }

    public GeoPoint ScreenToWorld(GeoPoint screen) => (screen - Offset) / Zoom;

    public GeoPoint WorldToScreen(GeoPoint world) => (world * Zoom) + Offset;

    /// <summary>Sets zoom and offset directly; animations use this after clamping their targets.</summary>
    public void Set(double zoom, GeoPoint offset)
    {
        if (!double.IsFinite(zoom) || zoom <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(zoom), zoom, "Zoom must be a positive finite number.");
        }

        if (!double.IsFinite(offset.X) || !double.IsFinite(offset.Y))
        {
            throw new ArgumentOutOfRangeException(nameof(offset), offset, "Offset must be finite.");
        }

        Zoom = zoom;
        Offset = offset;
    }

    public void PanBy(double dx, double dy) => Set(Zoom, Offset + new GeoPoint(dx, dy));

    /// <summary>Instant zoom by a factor (clamped) keeping the world point under the screen anchor fixed.</summary>
    public void ZoomAt(GeoPoint screenAnchor, double factor)
    {
        var worldAnchor = ScreenToWorld(screenAnchor);
        var zoom = CameraMath.ClampZoom(Zoom * factor);
        Set(zoom, screenAnchor - (worldAnchor * zoom));
    }

    /// <summary>Instant zoom (clamped) keeping the viewport centre fixed.</summary>
    public void SetZoom(double zoom)
    {
        var center = CenterWorld;
        var clamped = CameraMath.ClampZoom(zoom);
        Set(clamped, ViewportCenter - (center * clamped));
    }

    /// <summary>Pans so the world point sits at the viewport centre.</summary>
    public void CenterOn(GeoPoint world) => Set(Zoom, ViewportCenter - (world * Zoom));
}
