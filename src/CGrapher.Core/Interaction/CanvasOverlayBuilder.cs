using CGrapher.Core.Geometry;
using CGrapher.Core.HitTesting;
using CGrapher.Core.Model;
using CGrapher.Core.Routing;
using CGrapher.Core.Sections;
using CGrapher.Core.Snapping;

namespace CGrapher.Core.Interaction;

/// <summary>Collects overlay items for one snapshot, converting the design's pixel sizes to world units.</summary>
internal sealed class CanvasOverlayBuilder(double zoom)
{
    private readonly List<CanvasOverlayBox> selectionOutlines = [];
    private readonly List<CanvasOverlayHandle> cornerHandles = [];
    private readonly List<CanvasOverlayWireEnd> wireEndHandles = [];
    private readonly List<CanvasOverlayPort> ports = [];
    private readonly List<SnapGuideLine> guides = [];
    private CanvasOverlayBox? selectionBox;
    private CanvasOverlayBox? linkTarget;
    private CanvasOverlayBox? dropTarget;
    private GeoPath? linkPath;
    private GeoPath? pendingPath;
    private CanvasOverlayDot? pendingDrop;
    private CanvasOverlayDraft? draft;
    private GeoRect? marquee;
    private string? ghostWireId;
    private string? hoverWireId;
    private string? editingObjectId;

    /// <summary>Outlines the selected nodes near the visible area, which is all a frame can show, and boxes the whole selection.</summary>
    public void AddSelection(IReadOnlyList<DiagramNode> nodes, GeoRect visible)
    {
        var near = visible.Inflate(Px(CanvasOverlayMetrics.SelectionBoxInset));
        foreach (var node in nodes)
        {
            if (node.Bounds.Intersects(near))
            {
                selectionOutlines.Add(Box(node.Bounds, CanvasOverlayMetrics.SelectionInset, CanvasOverlayMetrics.SelectionCornerRadius));
            }
        }

        if (nodes.Count > 1 && GeoRect.Union(nodes.Select(node => node.Bounds)) is { } union)
        {
            selectionBox = Box(union, CanvasOverlayMetrics.SelectionBoxInset, 0);
        }
    }

    public void AddCornerHandles(DiagramNode node)
    {
        foreach (var handle in HitTester.CornerHandles(node, zoom))
        {
            cornerHandles.Add(new CanvasOverlayHandle(handle.Corner, handle.Bounds, Px(CanvasOverlayMetrics.HandleCornerRadius)));
        }
    }

    public void AddWireEnds(WireTerminals terminals)
    {
        var radius = Px(HitTestTolerances.WireEndRadius);
        wireEndHandles.Add(new CanvasOverlayWireEnd(DiagramWireEndRole.From, terminals.Start, radius));
        wireEndHandles.Add(new CanvasOverlayWireEnd(DiagramWireEndRole.To, terminals.End, radius));
    }

    public void AddPorts(DiagramNode node, DiagramPortSide? hotSide)
    {
        foreach (var side in ShapePorts.Sides)
        {
            var hot = side == hotSide;
            var radius = Px(hot ? CanvasOverlayMetrics.HotPortRadius : CanvasOverlayMetrics.PortRadius);
            ports.Add(new CanvasOverlayPort(side, ShapePorts.Position(node, side), radius, hot));
        }
    }

    /// <summary>Dragged wire preview: its path plus, when snapped, the target highlight and ports.</summary>
    public void SetLink(GeoPath path, DiagramNode? target, DiagramPortSide? targetSide)
    {
        linkPath = path;
        if (target is null)
        {
            return;
        }

        linkTarget = Box(target.Bounds, CanvasOverlayMetrics.LinkTargetInset, CanvasOverlayMetrics.LinkTargetCornerRadius);
        AddPorts(target, targetSide);
    }

    public void SetPending(GeoPath path, GeoPoint drop)
    {
        pendingPath = path;
        pendingDrop = new CanvasOverlayDot(drop, Px(CanvasOverlayMetrics.PendingDropRadius));
    }

    public void SetDraft(DiagramNodeKind kind, GeoRect bounds) => draft = new CanvasOverlayDraft(kind, bounds);

    public void SetMarquee(GeoRect bounds) => marquee = bounds;

    public void SetDropTarget(DiagramNode section) => dropTarget = new CanvasOverlayBox(section.Bounds, SectionMetrics.CornerRadius);

    public void AddGuides(IReadOnlyList<SnapGuideLine> lines) => guides.AddRange(lines);

    public void SetGhostWire(string wireId) => ghostWireId = wireId;

    public void SetHoverWire(string wireId) => hoverWireId = wireId;

    public void SetEditing(string? objectId) => editingObjectId = objectId;

    public CanvasOverlay Build() => new()
    {
        Zoom = zoom,
        SelectionOutlines = selectionOutlines.ToArray(),
        SelectionBox = selectionBox,
        CornerHandles = cornerHandles.ToArray(),
        WireEndHandles = wireEndHandles.ToArray(),
        Ports = ports.ToArray(),
        LinkPath = linkPath,
        LinkTarget = linkTarget,
        PendingPath = pendingPath,
        PendingDrop = pendingDrop,
        Draft = draft,
        Marquee = marquee,
        Guides = guides.ToArray(),
        DropTarget = dropTarget,
        GhostWireId = ghostWireId,
        HoverWireId = hoverWireId,
        EditingObjectId = editingObjectId,
    };

    private double Px(double pixels) => HitTestTolerances.ToWorld(pixels, zoom);

    private CanvasOverlayBox Box(GeoRect bounds, double insetPixels, double radiusPixels) =>
        new(bounds.Inflate(Px(insetPixels)), Px(radiusPixels));
}
