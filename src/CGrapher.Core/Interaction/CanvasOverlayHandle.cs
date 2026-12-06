using CGrapher.Core.Geometry;

namespace CGrapher.Core.Interaction;

/// <summary>Corner resize handle in world units.</summary>
public readonly record struct CanvasOverlayHandle(GeoCorner Corner, GeoRect Bounds, double CornerRadius);
