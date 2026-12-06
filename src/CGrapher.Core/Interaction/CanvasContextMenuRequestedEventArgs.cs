using CGrapher.Core.Geometry;

namespace CGrapher.Core.Interaction;

/// <summary>Context menu request; the hit item is already selected, or the selection cleared for empty canvas.</summary>
public sealed class CanvasContextMenuRequestedEventArgs(CanvasContextTarget target, string? objectId, GeoPoint screenPoint, GeoPoint worldPoint) : EventArgs
{
    public CanvasContextTarget Target { get; } = target;

    /// <summary>Id of the hit node, wire or section, or null for empty canvas.</summary>
    public string? ObjectId { get; } = objectId;

    public GeoPoint ScreenPoint { get; } = screenPoint;

    /// <summary>World point for canvas commands such as "Add shape here".</summary>
    public GeoPoint WorldPoint { get; } = worldPoint;
}
