using CGrapher.Core.Geometry;
using CGrapher.Core.Model;

namespace CGrapher.Core.Routing;

/// <summary>Resolved wire end points and the sides the wire leaves and enters through.</summary>
public readonly record struct WireTerminals(GeoPoint Start, DiagramPortSide StartSide, GeoPoint End, DiagramPortSide EndSide);
