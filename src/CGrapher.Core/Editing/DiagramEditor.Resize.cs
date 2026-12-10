using CGrapher.Core.Geometry;

namespace CGrapher.Core.Editing;

public sealed partial class DiagramEditor
{
    private const GeoSides HorizontalSides = GeoSides.West | GeoSides.East;
    private const GeoSides VerticalSides = GeoSides.North | GeoSides.South;

    private ResizeSession? resize;

    /// <summary>Starts dragging a corner handle of a node.</summary>
    public void BeginResize(string nodeId, GeoCorner corner, GeoPoint pointer) => BeginResize(nodeId, corner.Sides(), pointer);

    /// <summary>Starts dragging one side of a node, or the two sides that meet at a corner.</summary>
    public void BeginResize(string nodeId, GeoSides sides, GeoPoint pointer)
    {
        if (!IsSideOrCorner(sides))
        {
            throw new ArgumentOutOfRangeException(nameof(sides), sides, "A resize moves one side or two adjacent sides.");
        }

        EnsureNoGesture();
        CompletePendingEdit();
        var node = Document.GetNode(nodeId);
        resize = new ResizeSession(nodeId, sides, pointer, node.Bounds, MinSizeOf(node.Kind));
    }

    /// <summary>Moves only the dragged sides, with minimum sizes and snapping; keepAspect is Shift, bypassSnapping is Alt.</summary>
    public GeoRect UpdateResize(GeoPoint pointer, bool keepAspect, bool bypassSnapping)
    {
        var session = resize ?? throw NoGesture("resize");
        if (Document.FindNode(session.NodeId) is not { } node)
        {
            resize = null;
            Notify(DiagramEditorChanges.GestureInterrupted);
            return session.Original;
        }

        var bounds = ResizedBounds(session, pointer, keepAspect, bypassSnapping);
        Document.ReplaceNode(node.WithBounds(bounds));
        session.HasResized = true;
        Notify(DiagramEditorChanges.Content);
        return bounds;
    }

    /// <summary>Finishes the resize: sections adopt or release contents, shapes re-parent.</summary>
    public void EndResize()
    {
        var session = resize ?? throw NoGesture("resize");
        resize = null;
        if (!session.HasResized || Document.FindNode(session.NodeId) is null)
        {
            return;
        }

        ReparentAfterGeometryChange(session.NodeId);
        CommitAndNotify(DiagramEditorChanges.Content);
    }

    public void CancelResize()
    {
        _ = resize ?? throw NoGesture("resize");
        RestoreResizeOrigin();
        resize = null;
        Notify(DiagramEditorChanges.Content);
    }

    // At least one side, at most one per axis, and nothing beyond the four sides.
    private static bool IsSideOrCorner(GeoSides sides)
    {
        var horizontal = sides & HorizontalSides;
        var vertical = sides & VerticalSides;
        return sides != GeoSides.None && (horizontal | vertical) == sides && horizontal != HorizontalSides && vertical != VerticalSides;
    }

    /// <summary>Each axis on its own: a dragged side snaps and stops short of the opposite side, an undragged axis stays put.</summary>
    private GeoRect ResizedBounds(ResizeSession session, GeoPoint pointer, bool keepAspect, bool bypassSnapping)
    {
        var (original, sides, minSize) = (session.Original, session.Sides, session.MinSize);
        var (west, north) = (sides.HasFlag(GeoSides.West), sides.HasFlag(GeoSides.North));
        var (east, south) = (sides.HasFlag(GeoSides.East), sides.HasFlag(GeoSides.South));
        var dx = pointer.X - session.Start.X;
        var dy = pointer.Y - session.Start.Y;
        var x1 = west ? Math.Min(DraggedEdge(original.X + dx, bypassSnapping), original.Right - minSize) : original.X;
        var x2 = east ? Math.Max(DraggedEdge(original.Right + dx, bypassSnapping), original.X + minSize) : original.Right;
        var y1 = north ? Math.Min(DraggedEdge(original.Y + dy, bypassSnapping), original.Bottom - minSize) : original.Y;
        var y2 = south ? Math.Max(DraggedEdge(original.Bottom + dy, bypassSnapping), original.Y + minSize) : original.Bottom;
        if (keepAspect)
        {
            var (width, height) = AspectSize(original, x2 - x1, y2 - y1, west || east, north || south, minSize);
            (x1, x2) = AnchoredSpan(x1, x2, width, west, east);
            (y1, y2) = AnchoredSpan(y1, y2, height, north, south);
        }

        return new GeoRect(x1, y1, x2 - x1, y2 - y1);
    }

    private double DraggedEdge(double edge, bool bypassSnapping) => bypassSnapping ? edge : Snap(edge);

    /// <summary>Fits the size to the original ratio led by the dragged axis (by the tighter one at a corner), then scales it up so neither side ends below the minimum.</summary>
    private static (double Width, double Height) AspectSize(GeoRect original, double width, double height, bool widthDragged, bool heightDragged, double minSize)
    {
        var ratio = original.Width / original.Height;
        (width, height) = (widthDragged, heightDragged) switch
        {
            (true, false) => (width, width / ratio),
            (false, true) => (height * ratio, height),
            _ => width / height > ratio ? (height * ratio, height) : (width, width / ratio),
        };
        var grow = Math.Max(1, minSize / Math.Min(width, height));
        return (width * grow, height * grow);
    }

    /// <summary>Lays a new size on one axis: the side opposite a dragged one stays put, and an axis with no dragged side keeps its centre.</summary>
    private static (double Low, double High) AnchoredSpan(double low, double high, double size, bool lowDragged, bool highDragged)
    {
        if (lowDragged)
        {
            return (high - size, high);
        }

        if (highDragged)
        {
            return (low, low + size);
        }

        var centre = (low + high) / 2;
        return (centre - (size / 2), centre + (size / 2));
    }

    private void RestoreResizeOrigin()
    {
        if (resize is not null && Document.FindNode(resize.NodeId) is { } node)
        {
            Document.ReplaceNode(node.WithBounds(resize.Original));
        }
    }

    private sealed class ResizeSession(string nodeId, GeoSides sides, GeoPoint start, GeoRect original, double minSize)
    {
        public string NodeId { get; } = nodeId;

        public GeoSides Sides { get; } = sides;

        public GeoPoint Start { get; } = start;

        public GeoRect Original { get; } = original;

        public double MinSize { get; } = minSize;

        public bool HasResized { get; set; }
    }
}
