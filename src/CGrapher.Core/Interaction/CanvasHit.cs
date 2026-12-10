using CGrapher.Core.Geometry;
using CGrapher.Core.Model;

namespace CGrapher.Core.Interaction;

/// <summary>Resolved press target; Id is empty for the canvas, Sides (what a resize drags) and WireEnd only matter for their kinds.</summary>
internal readonly record struct CanvasHit(CanvasHitKind Kind, string Id, DiagramPortSide? Port, GeoSides Sides, DiagramWireEndRole WireEnd)
{
    public static CanvasHit Canvas => new(CanvasHitKind.Canvas, string.Empty, null, default, default);

    public static CanvasHit Of(CanvasHitKind kind, string id) => new(kind, id, null, default, default);

    public static CanvasHit OfCorner(string nodeId, GeoCorner corner) => new(CanvasHitKind.CornerHandle, nodeId, null, corner.Sides(), default);

    public static CanvasHit OfSides(string nodeId, GeoSides sides) => new(CanvasHitKind.SideHandle, nodeId, null, sides, default);

    public static CanvasHit OfWireEnd(string wireId, DiagramWireEndRole role) => new(CanvasHitKind.WireEnd, wireId, null, default, role);

    public static CanvasHit OfPort(string nodeId, DiagramPortSide side) => new(CanvasHitKind.Port, nodeId, side, default, default);
}
