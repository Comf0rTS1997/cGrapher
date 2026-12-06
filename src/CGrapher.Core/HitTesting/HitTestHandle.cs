using CGrapher.Core.Geometry;

namespace CGrapher.Core.HitTesting;

/// <summary>Corner resize handle and its world-space box.</summary>
public readonly record struct HitTestHandle(GeoCorner Corner, GeoRect Bounds);
