namespace CGrapher.Core.HitTesting;

/// <summary>Pointer tolerances in screen pixels; divide by zoom (see <see cref="ToWorld"/>) before hit testing.</summary>
public static class HitTestTolerances
{
    /// <summary>Padding around a node that still counts as hovering it.</summary>
    public const double HoverPadding = 14;

    /// <summary>Distance from a port that grabs it to start a wire.</summary>
    public const double PortHit = 11;

    /// <summary>Distance at which a dragged wire end snaps to a node and port.</summary>
    public const double PortSnap = 22;

    /// <summary>Half of the invisible stroke that makes wires clickable.</summary>
    public const double WireHit = 7;

    /// <summary>Pointer travel before a press becomes a drag.</summary>
    public const double DragSlop = 3;

    /// <summary>A new wire dropped on empty canvas, or a free wire released anywhere, closer than this to its start is discarded.</summary>
    public const double NewWireEndMinDrag = 40;

    /// <summary>A draw gesture smaller than this in both directions places a default-size node.</summary>
    public const double DrawClickSize = 6;

    /// <summary>Side length of a corner resize handle.</summary>
    public const double HandleSize = 8;

    /// <summary>Distance a resize handle sits outside the node corner.</summary>
    public const double HandleOffset = 3;

    /// <summary>Half of the invisible band along each side of a selected node that drags that side.</summary>
    public const double SideHit = 5;

    /// <summary>Radius of the draggable end handles of a selected wire.</summary>
    public const double WireEndRadius = 5;

    public static double ToWorld(double pixels, double zoom)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(zoom);
        return pixels / zoom;
    }
}
