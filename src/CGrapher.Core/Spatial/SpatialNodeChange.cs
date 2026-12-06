using CGrapher.Core.Geometry;

namespace CGrapher.Core.Spatial;

/// <summary>A box a changed node drew in before or after the change.</summary>
public readonly record struct SpatialNodeChange(string Id, GeoRect Bounds);
