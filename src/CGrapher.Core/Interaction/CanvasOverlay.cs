using CGrapher.Core.Geometry;
using CGrapher.Core.Snapping;

namespace CGrapher.Core.Interaction;

/// <summary>Immutable overlay snapshot in world units; strokes are drawn at a constant screen width (divide by Zoom).</summary>
public sealed record CanvasOverlay
{
    /// <summary>Camera zoom the snapshot was sized for.</summary>
    public required double Zoom { get; init; }

    public required IReadOnlyList<CanvasOverlayBox> SelectionOutlines { get; init; }

    /// <summary>Dashed box around two or more selected nodes.</summary>
    public required CanvasOverlayBox? SelectionBox { get; init; }

    public required IReadOnlyList<CanvasOverlayHandle> CornerHandles { get; init; }

    public required IReadOnlyList<CanvasOverlayWireEnd> WireEndHandles { get; init; }

    /// <summary>Ports of the hovered node, or of the link target while a wire is dragged.</summary>
    public required IReadOnlyList<CanvasOverlayPort> Ports { get; init; }

    /// <summary>Dashed path of the wire being dragged.</summary>
    public required GeoPath? LinkPath { get; init; }

    /// <summary>Highlight around the node a dragged wire would attach to.</summary>
    public required CanvasOverlayBox? LinkTarget { get; init; }

    /// <summary>Dashed path of the wire waiting for a shape picker choice.</summary>
    public required GeoPath? PendingPath { get; init; }

    public required CanvasOverlayDot? PendingDrop { get; init; }

    public required CanvasOverlayDraft? Draft { get; init; }

    public required GeoRect? Marquee { get; init; }

    public required IReadOnlyList<SnapGuideLine> Guides { get; init; }

    /// <summary>Outline of the section that would receive the moved nodes.</summary>
    public required CanvasOverlayBox? DropTarget { get; init; }

    /// <summary>Wire whose end is being dragged; draw it faded.</summary>
    public required string? GhostWireId { get; init; }

    /// <summary>Wire under the idle select-tool pointer; draw the faint hover halo.</summary>
    public required string? HoverWireId { get; init; }

    /// <summary>Object whose label is open in the in-place editor; hide its drawn label.</summary>
    public required string? EditingObjectId { get; init; }
}
