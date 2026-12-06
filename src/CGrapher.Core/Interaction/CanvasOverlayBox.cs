using CGrapher.Core.Geometry;

namespace CGrapher.Core.Interaction;

/// <summary>Rounded overlay rectangle in world units.</summary>
public readonly record struct CanvasOverlayBox(GeoRect Bounds, double CornerRadius);
