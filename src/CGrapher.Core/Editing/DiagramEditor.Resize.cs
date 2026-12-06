using CGrapher.Core.Geometry;

namespace CGrapher.Core.Editing;

public sealed partial class DiagramEditor
{
    private ResizeSession? resize;

    /// <summary>Starts dragging a corner handle of a node.</summary>
    public void BeginResize(string nodeId, GeoCorner corner, GeoPoint pointer)
    {
        EnsureNoGesture();
        CompletePendingEdit();
        var node = Document.GetNode(nodeId);
        resize = new ResizeSession(nodeId, corner, pointer, node.Bounds, MinSizeOf(node.Kind));
    }

    /// <summary>Resizes from the opposite corner with minimum sizes and snapping; keepAspect is Shift, bypassSnapping is Alt.</summary>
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

    private GeoRect ResizedBounds(ResizeSession session, GeoPoint pointer, bool keepAspect, bool bypassSnapping)
    {
        var original = session.Original;
        var west = session.Corner is GeoCorner.NorthWest or GeoCorner.SouthWest;
        var north = session.Corner is GeoCorner.NorthWest or GeoCorner.NorthEast;
        var (x1, y1, x2, y2) = (original.X, original.Y, original.Right, original.Bottom);
        var cornerX = (west ? x1 : x2) + pointer.X - session.Start.X;
        var cornerY = (north ? y1 : y2) + pointer.Y - session.Start.Y;
        var snappedX = bypassSnapping ? cornerX : Snap(cornerX);
        var snappedY = bypassSnapping ? cornerY : Snap(cornerY);
        (x1, x2) = west ? (Math.Min(snappedX, x2 - session.MinSize), x2) : (x1, Math.Max(snappedX, x1 + session.MinSize));
        (y1, y2) = north ? (Math.Min(snappedY, y2 - session.MinSize), y2) : (y1, Math.Max(snappedY, y1 + session.MinSize));
        if (keepAspect)
        {
            var (width, height) = AspectSize(original, x2 - x1, y2 - y1, session.MinSize);
            (x1, x2) = west ? (x2 - width, x2) : (x1, x1 + width);
            (y1, y2) = north ? (y2 - height, y2) : (y1, y1 + height);
        }

        return new GeoRect(x1, y1, x2 - x1, y2 - y1);
    }

    /// <summary>Trims one side to the original ratio, then scales both up again so neither side ends below the minimum.</summary>
    private static (double Width, double Height) AspectSize(GeoRect original, double width, double height, double minSize)
    {
        var ratio = original.Width / original.Height;
        (width, height) = width / height > ratio ? (height * ratio, height) : (width, width / ratio);
        var grow = Math.Max(1, minSize / Math.Min(width, height));
        return (width * grow, height * grow);
    }

    private void RestoreResizeOrigin()
    {
        if (resize is not null && Document.FindNode(resize.NodeId) is { } node)
        {
            Document.ReplaceNode(node.WithBounds(resize.Original));
        }
    }

    private sealed class ResizeSession(string nodeId, GeoCorner corner, GeoPoint start, GeoRect original, double minSize)
    {
        public string NodeId { get; } = nodeId;

        public GeoCorner Corner { get; } = corner;

        public GeoPoint Start { get; } = start;

        public GeoRect Original { get; } = original;

        public double MinSize { get; } = minSize;

        public bool HasResized { get; set; }
    }
}
