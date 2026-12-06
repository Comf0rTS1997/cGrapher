using CGrapher.Core.Geometry;

namespace CGrapher.Core.Snapping;

/// <summary>Grid snapping in world units.</summary>
public static class SnapGrid
{
    /// <summary>Snap increment for moving, resizing and placing nodes.</summary>
    public const double Step = 10;

    public static double Snap(double value) => GeoMath.RoundHalfUp(value / Step) * Step;

    public static double Snap(double value, bool enabled) => enabled ? Snap(value) : value;

    public static GeoPoint Snap(GeoPoint point, bool enabled) => new(Snap(point.X, enabled), Snap(point.Y, enabled));
}
