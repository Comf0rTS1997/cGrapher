using CGrapher.Core.Geometry;

namespace CGrapher.Core.Routing;

/// <summary>Routed wire path and the point halfway along it.</summary>
public sealed record WireRoute(GeoPath Path, GeoPoint Midpoint);
