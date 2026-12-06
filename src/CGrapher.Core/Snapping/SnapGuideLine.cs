using CGrapher.Core.Geometry;

namespace CGrapher.Core.Snapping;

/// <summary>Smart-guide segment in world coordinates.</summary>
public readonly record struct SnapGuideLine(GeoPoint Start, GeoPoint End);
