using CGrapher.Core.Camera;
using CGrapher.Core.Editing;
using CGrapher.Core.Geometry;
using CGrapher.Core.HitTesting;
using CGrapher.Core.Model;
using CGrapher.Core.Routing;
using CGrapher.Core.Sections;
using CGrapher.Core.Spatial;

namespace CGrapher.Core.Interaction;

/// <summary>Canvas hit testing in the design's layer order: titles and handles over shapes, shapes over wires, wires over sections.</summary>
internal sealed class CanvasHitResolver(DiagramEditor editor, CameraState camera, ICanvasLabelMeasurer labels)
{
    /// <summary>Height in world units of a wire label chip (12 px text on an 18 px line).</summary>
    private const double WireLabelChipHeight = 18;

    private const int NoRevision = -1;

    private readonly List<SpatialWireEntry> wireCandidates = [];
    private int sectionRevision = NoRevision;
    private IReadOnlyList<DiagramNode> sectionsByDepth = [];

    /// <summary>Select-tool target: handles, wire ends, section titles, ports, nodes, wires, section bodies, then canvas.</summary>
    public CanvasHit ResolveSelect(GeoPoint world, GeoPoint screen) => ResolveSelect(world, screen, HoverNodeAt(world));

    /// <summary>Select-tool target with <see cref="HoverNodeAt"/> at the same point already looked up by the caller.</summary>
    public CanvasHit ResolveSelect(GeoPoint world, GeoPoint screen, DiagramNode? hoverNode) =>
        CornerHandleAt(world)
        ?? WireEndAt(world)
        ?? Hit(CanvasHitKind.SectionTitle, SectionTitleIdAt(screen))
        ?? PortHitAt(hoverNode, world)
        ?? Hit(CanvasHitKind.Node, NodeIdUnder(world, hoverNode))
        ?? Hit(CanvasHitKind.Wire, WireIdAt(world))
        ?? Hit(CanvasHitKind.SectionBody, SectionIdAt(world))
        ?? CanvasHit.Canvas;

    /// <summary>True when the point is on a corner handle of the lone selected node or an end handle of the lone selected wire.</summary>
    public bool IsOnSelectionHandle(GeoPoint world) => CornerHandleAt(world) is not null || WireEndAt(world) is not null;

    /// <summary>Node under the pointer with the hover padding that also reaches its ports.</summary>
    public DiagramNode? HoverNodeAt(GeoPoint world) =>
        editor.HitTester.NodeAt(world, HitTestTolerances.ToWorld(HitTestTolerances.HoverPadding, camera.Zoom));

    public DiagramPortSide? PortAt(DiagramNode node, GeoPoint world) => HitTester.PortAt(node, world, camera.Zoom);

    /// <summary>Topmost shape whose box contains the point exactly.</summary>
    public string? NodeIdAt(GeoPoint world) => editor.HitTester.NodeAt(world, 0)?.Id;

    public string? SectionIdAt(GeoPoint world) => editor.HitTester.SectionAt(world)?.Id;

    /// <summary>Topmost wire whose stroke or label chip is under the point.</summary>
    public string? WireIdAt(GeoPoint world)
    {
        var tolerance = HitTestTolerances.ToWorld(HitTestTolerances.WireHit, camera.Zoom);
        editor.Spatial.WiresIntersecting(HitTester.QueryBox(world, tolerance), wireCandidates);
        for (var i = wireCandidates.Count - 1; i >= 0; i--)
        {
            var entry = wireCandidates[i];
            if (IsOnStroke(entry, world, tolerance) || IsOnLabel(entry.Wire, entry.Geometry, world))
            {
                return entry.Wire.Id;
            }
        }

        return null;
    }

    /// <summary>Section whose screen-space title chip is under the point; deeper sections draw on top.</summary>
    public string? SectionTitleIdAt(GeoPoint screen)
    {
        var sections = SectionsByDepth();
        for (var i = sections.Count - 1; i >= 0; i--)
        {
            if (SectionTitleLayout.ScreenBounds(sections[i], camera) is not { } box)
            {
                continue;
            }

            var chip = box with
            {
                Width = Math.Min(box.Width, labels.SectionTitleWidth(sections[i])),
            };
            if (chip.Contains(screen))
            {
                return sections[i].Id;
            }
        }

        return null;
    }

    private static CanvasHit? Hit(CanvasHitKind kind, string? id) => id is null ? null : CanvasHit.Of(kind, id);

    // The bounding box rejects far wires before the exact distance walks the whole polyline.
    private static bool IsOnStroke(SpatialWireEntry entry, GeoPoint world, double tolerance) =>
        entry.StrokeBounds.Inflate(tolerance).Contains(world) && entry.Geometry.DistanceTo(world) <= tolerance;

    // The hover node passed the same clip test with padding, so when its exact box holds the point no shape above it can.
    private string? NodeIdUnder(GeoPoint world, DiagramNode? hoverNode) =>
        hoverNode is not null && hoverNode.Bounds.Contains(world) ? hoverNode.Id : NodeIdAt(world);

    private IReadOnlyList<DiagramNode> SectionsByDepth()
    {
        if (sectionRevision != editor.ContentRevision)
        {
            sectionsByDepth = editor.Sections.SectionsByDepth();
            sectionRevision = editor.ContentRevision;
        }

        return sectionsByDepth;
    }

    private CanvasHit? CornerHandleAt(GeoPoint world)
    {
        if (SingleSelectedId() is not { } id || editor.Document.FindNode(id) is not { } node)
        {
            return null;
        }

        return HitTester.CornerHandleAt(node, world, camera.Zoom) is { } corner ? CanvasHit.OfCorner(id, corner) : null;
    }

    private CanvasHit? WireEndAt(GeoPoint world)
    {
        if (SingleSelectedId() is not { } id || editor.Document.FindWire(id) is not { } wire)
        {
            return null;
        }

        return editor.HitTester.WireEndAt(wire, world, camera.Zoom) is { } role ? CanvasHit.OfWireEnd(id, role) : null;
    }

    private CanvasHit? PortHitAt(DiagramNode? hoverNode, GeoPoint world)
    {
        if (hoverNode is null)
        {
            return null;
        }

        return PortAt(hoverNode, world) is { } side ? CanvasHit.OfPort(hoverNode.Id, side) : null;
    }

    // The cheap row check comes first so text is measured only for labels level with the pointer.
    private bool IsOnLabel(DiagramWire wire, WireGeometry geometry, GeoPoint world)
    {
        var anchor = geometry.LabelAnchor;
        if (wire.Label.Length == 0 || Math.Abs(world.Y - anchor.Y) > WireLabelChipHeight / 2)
        {
            return false;
        }

        var width = labels.WireLabelWidth(wire);
        return new GeoRect(anchor.X - (width / 2), anchor.Y - (WireLabelChipHeight / 2), width, WireLabelChipHeight).Contains(world);
    }

    private string? SingleSelectedId() => editor.SelectedIds.Count == 1 ? editor.SelectedIds.First() : null;
}
