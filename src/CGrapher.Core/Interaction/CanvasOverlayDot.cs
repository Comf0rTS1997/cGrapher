using CGrapher.Core.Geometry;

namespace CGrapher.Core.Interaction;

/// <summary>Overlay circle in world units.</summary>
public readonly record struct CanvasOverlayDot(GeoPoint Center, double Radius);
