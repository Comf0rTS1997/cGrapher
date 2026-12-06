using CGrapher.Core.Geometry;
using CGrapher.Core.Model;
using CGrapher.Core.Routing;
using CGrapher.Core.Sections;
using CGrapher.Core.Spatial;

namespace CGrapher.Core.HitTesting;

/// <summary>World-space hit testing through the spatial index; nodes draw above wires, so callers test nodes first.</summary>
public sealed class HitTester
{
    // Index queries keep touching edges out while hit tests count them in, so the query box reaches a little further.
    private const double QuerySlack = 1;

    private static readonly GeoCorner[] corners = Enum.GetValues<GeoCorner>();

    private readonly DiagramDocument document;
    private readonly SectionHierarchy sections;
    private readonly SpatialIndex spatial;
    private readonly List<DiagramNode> nodeCandidates = [];
    private readonly List<SpatialWireEntry> wireCandidates = [];

    public HitTester(DiagramDocument document, SectionHierarchy sections, SpatialIndex spatial)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(sections);
        ArgumentNullException.ThrowIfNull(spatial);
        this.document = document;
        this.sections = sections;
        this.spatial = spatial;
    }

    /// <summary>Topmost connectable node whose bounds grown by the padding contain the point; sections never match, nor parts clipped away by a node's sections.</summary>
    public DiagramNode? NodeAt(GeoPoint point, double padding, string? excludedId)
    {
        spatial.NodesIntersecting(QueryBox(point, padding), nodeCandidates);
        for (var i = nodeCandidates.Count - 1; i >= 0; i--)
        {
            var node = nodeCandidates[i];
            if (!node.IsSection && node.Id != excludedId && node.Bounds.Inflate(padding).Contains(point) && IsInsideSectionClip(node, point))
            {
                return node;
            }
        }

        return null;
    }

    public DiagramNode? NodeAt(GeoPoint point, double padding) => NodeAt(point, padding, null);

    /// <summary>Innermost section containing the point: deepest first, then topmost in z-order.</summary>
    public DiagramNode? SectionAt(GeoPoint point)
    {
        spatial.NodesIntersecting(QueryBox(point, 0), nodeCandidates);
        DiagramNode? best = null;
        var bestDepth = -1;
        foreach (var node in nodeCandidates)
        {
            if (!node.IsSection || !node.Bounds.Contains(point))
            {
                continue;
            }

            var depth = sections.DepthOf(node);
            if (depth >= bestDepth)
            {
                best = node;
                bestDepth = depth;
            }
        }

        return best;
    }

    /// <summary>Topmost wire whose stroke passes within the world tolerance of the point.</summary>
    public DiagramWire? WireAt(GeoPoint point, double tolerance)
    {
        spatial.WiresIntersecting(QueryBox(point, tolerance), wireCandidates);
        for (var i = wireCandidates.Count - 1; i >= 0; i--)
        {
            if (wireCandidates[i].Geometry.DistanceTo(point) <= tolerance)
            {
                return wireCandidates[i].Wire;
            }
        }

        return null;
    }

    /// <summary>Marquee selection: shapes by overlap, sections only when fully enclosed.</summary>
    public IReadOnlyList<DiagramNode> NodesInMarquee(GeoRect marquee) => document.Nodes
        .Where(node => node.IsSection ? marquee.Contains(node.Bounds) : marquee.Intersects(node.Bounds))
        .ToArray();

    /// <summary>End handle of a selected wire under the point; the "to" handle is on top.</summary>
    public DiagramWireEndRole? WireEndAt(DiagramWire wire, GeoPoint point, double zoom)
    {
        ArgumentNullException.ThrowIfNull(wire);
        var terminals = WireRouter.ResolveTerminals(document, wire);
        var radius = HitTestTolerances.ToWorld(HitTestTolerances.WireEndRadius, zoom);
        if (terminals.End.DistanceTo(point) <= radius)
        {
            return DiagramWireEndRole.To;
        }

        return terminals.Start.DistanceTo(point) <= radius ? DiagramWireEndRole.From : null;
    }

    /// <summary>Corner resize handles of a selected node; their size stays constant on screen.</summary>
    public static IReadOnlyList<HitTestHandle> CornerHandles(DiagramNode node, double zoom)
    {
        ArgumentNullException.ThrowIfNull(node);
        var size = HitTestTolerances.ToWorld(HitTestTolerances.HandleSize, zoom);
        var offset = HitTestTolerances.ToWorld(HitTestTolerances.HandleOffset, zoom);
        var handles = new HitTestHandle[corners.Length];
        for (var i = 0; i < corners.Length; i++)
        {
            var (signX, signY) = CornerSigns(corners[i]);
            var x = (signX < 0 ? node.X : node.Bounds.Right) + (signX * offset);
            var y = (signY < 0 ? node.Y : node.Bounds.Bottom) + (signY * offset);
            handles[i] = new HitTestHandle(corners[i], new GeoRect(x - (size / 2), y - (size / 2), size, size));
        }

        return handles;
    }

    public static GeoCorner? CornerHandleAt(DiagramNode node, GeoPoint point, double zoom)
    {
        foreach (var handle in CornerHandles(node, zoom))
        {
            if (handle.Bounds.Contains(point))
            {
                return handle.Corner;
            }
        }

        return null;
    }

    /// <summary>Port under the pointer for hover highlighting and starting a wire.</summary>
    public static DiagramPortSide? PortAt(DiagramNode node, GeoPoint point, double zoom) =>
        ShapePorts.NearestPort(node, point, HitTestTolerances.ToWorld(HitTestTolerances.PortHit, zoom));

    /// <summary>Box around the point that overlaps everything within the reach of it, touching edges included.</summary>
    internal static GeoRect QueryBox(GeoPoint point, double reach)
    {
        var half = reach + QuerySlack;
        return new GeoRect(point.X - half, point.Y - half, 2 * half, 2 * half);
    }

    // Only nodes whose box already contains the point get here, so the clip is built for a handful of candidates at most.
    private bool IsInsideSectionClip(DiagramNode node, GeoPoint point) =>
        node.ParentId is null || SectionClipPath.Of(document, node).Contains(point);

    private static (int X, int Y) CornerSigns(GeoCorner corner) => corner switch
    {
        GeoCorner.NorthWest => (-1, -1),
        GeoCorner.NorthEast => (1, -1),
        GeoCorner.SouthEast => (1, 1),
        _ => (-1, 1),
    };
}
