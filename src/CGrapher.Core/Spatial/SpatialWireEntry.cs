using CGrapher.Core.Geometry;
using CGrapher.Core.Model;
using CGrapher.Core.Routing;

namespace CGrapher.Core.Spatial;

/// <summary>Routed wire with the node records it was routed from; it stays valid while all three records are unchanged.</summary>
public sealed class SpatialWireEntry
{
    internal SpatialWireEntry(DiagramWire wire, DiagramNode? from, DiagramNode? to, WireGeometry geometry, GeoRect strokeBounds, GeoRect routeBounds, GeoRect bounds, GeoRect[] footprint)
    {
        Wire = wire;
        From = from;
        To = to;
        Geometry = geometry;
        StrokeBounds = strokeBounds;
        RouteBounds = routeBounds;
        Bounds = bounds;
        FootprintPieces = footprint;
        Footprint = Array.AsReadOnly(footprint);
    }

    public DiagramWire Wire { get; }

    /// <summary>Node the from end is attached to when routed, or null for a loose end.</summary>
    public DiagramNode? From { get; }

    public DiagramNode? To { get; }

    public WireGeometry Geometry { get; }

    /// <summary>Box of the flattened stroke path, for cheap rejection before exact hit tests.</summary>
    public GeoRect StrokeBounds { get; }

    /// <summary>Box of the stroke and both end points without halo, arrowheads or label, which is what framing and marquees count.</summary>
    public GeoRect RouteBounds { get; }

    /// <summary>Conservative box of everything the wire draws: stroke, halo, arrowheads and label chip.</summary>
    public GeoRect Bounds { get; }

    /// <summary>Boxes along the route, each about a grid cell long and grown by the drawing margin, plus the label chip; together they cover everything the wire draws.</summary>
    public IReadOnlyList<GeoRect> Footprint { get; }

    internal GeoRect[] FootprintPieces { get; }

    /// <summary>True when the area overlaps the footprint, which for a long wire is far less than its box.</summary>
    public bool Touches(GeoRect area)
    {
        foreach (var piece in FootprintPieces)
        {
            if (piece.Intersects(area))
            {
                return true;
            }
        }

        return false;
    }

    internal bool IsCurrent(DiagramWire wire, DiagramNode? from, DiagramNode? to) =>
        ReferenceEquals(Wire, wire) && ReferenceEquals(From, from) && ReferenceEquals(To, to);
}
