using CGrapher.Core.Geometry;
using CGrapher.Core.Model;

namespace CGrapher.Core.Spatial;

/// <summary>Grid index of node and wire bounds plus routed wire geometry, refreshed incrementally from the document, so frame and pointer queries skip what is far away.</summary>
public sealed partial class SpatialIndex
{
    private const int NoVersion = -1;
    private const int NoIndex = -1;

    private readonly DiagramDocument document;
    private readonly SpatialGrid nodeGrid = new();
    private readonly HashSet<int> candidates = [];
    private readonly List<int> hitIndices = [];
    private readonly List<SpatialNodeChange> changedNodes = [];
    private readonly List<SpatialWireEntry> changedWires = [];
    private readonly HashSet<string> changedNodeIds = new(StringComparer.Ordinal);
    private DiagramNode[] nodes = [];
    private GeoRect[] nodeBounds = [];
    private int contentVersion = NoVersion;
    private int nodeOrderVersion = NoVersion;
    private bool everythingChanged;

    public SpatialIndex(DiagramDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        this.document = document;
    }

    /// <summary>Raised by the refresh a query triggers after the content changed, with the world areas whose drawing changed.</summary>
    public event EventHandler<SpatialChangedEventArgs>? Changed;

    /// <summary>Box a node draws in: its bounds plus the caption under a fill-mode image.</summary>
    public static GeoRect NodeBounds(DiagramNode node)
    {
        ArgumentNullException.ThrowIfNull(node);
        if (node.ImageId is null || node.ImageMode != DiagramImageMode.Fill)
        {
            return node.Bounds;
        }

        var caption = ShapeLayout.LabelBox(node).Offset(node.X, node.Y);
        return Union(node.Bounds, caption);
    }

    /// <summary>Nodes, sections included, whose drawn box overlaps the area, in z-order.</summary>
    public IReadOnlyList<DiagramNode> NodesIntersecting(GeoRect area)
    {
        CollectNodeHits(area);
        var hits = new DiagramNode[hitIndices.Count];
        for (var i = 0; i < hits.Length; i++)
        {
            hits[i] = nodes[hitIndices[i]];
        }

        return hits;
    }

    /// <summary>Replaces the list's contents with the nodes whose drawn box overlaps the area, in z-order, allocating nothing once the list has grown.</summary>
    public void NodesIntersecting(GeoRect area, List<DiagramNode> results)
    {
        ArgumentNullException.ThrowIfNull(results);
        CollectNodeHits(area);
        results.Clear();
        foreach (var index in hitIndices)
        {
            results.Add(nodes[index]);
        }
    }

    /// <summary>Brings the index up to date with the document; queries call it, so callers only need it to get <see cref="Changed"/> early.</summary>
    public void Refresh()
    {
        if (contentVersion == document.ContentVersion && !labelsStale)
        {
            return;
        }

        changedNodes.Clear();
        changedWires.Clear();
        changedNodeIds.Clear();
        everythingChanged = false;
        if (nodeOrderVersion == document.NodeOrderVersion)
        {
            UpdateNodes();
        }
        else
        {
            RebuildNodes();
        }

        RefreshWires();
        contentVersion = document.ContentVersion;
        labelsStale = false;
        Changed?.Invoke(this, new SpatialChangedEventArgs([.. changedNodes], [.. changedWires], everythingChanged));
    }

    private static GeoRect Union(GeoRect a, GeoRect b)
    {
        var left = Math.Min(a.X, b.X);
        var top = Math.Min(a.Y, b.Y);
        return new GeoRect(left, top, Math.Max(a.Right, b.Right) - left, Math.Max(a.Bottom, b.Bottom) - top);
    }

    // The hit list is reused across queries, so a pointer move allocates nothing here.
    private void CollectNodeHits(GeoRect area)
    {
        Refresh();
        CollectCandidates(nodeGrid, area);
        foreach (var index in candidates)
        {
            if (nodeBounds[index].Intersects(area))
            {
                hitIndices.Add(index);
            }
        }

        hitIndices.Sort();
    }

    private void CollectCandidates(SpatialGrid grid, GeoRect area)
    {
        candidates.Clear();
        hitIndices.Clear();
        grid.Query(area, candidates);
    }

    private void UpdateNodes()
    {
        var current = document.Nodes;
        for (var i = 0; i < current.Count; i++)
        {
            if (!ReferenceEquals(nodes[i], current[i]))
            {
                var bounds = NodeBounds(current[i]);
                nodeGrid.Remove(i, nodeBounds[i]);
                nodeGrid.Insert(i, bounds);
                changedNodes.Add(new SpatialNodeChange(current[i].Id, nodeBounds[i]));
                changedNodes.Add(new SpatialNodeChange(current[i].Id, bounds));
                changedNodeIds.Add(current[i].Id);
                nodes[i] = current[i];
                nodeBounds[i] = bounds;
            }
        }
    }

    // Added, removed and replaced nodes are diffed by id; survivors that changed their relative order change the drawing everywhere.
    private void RebuildNodes()
    {
        var previous = new Dictionary<string, (DiagramNode Node, GeoRect Bounds, int Index)>(nodes.Length, StringComparer.Ordinal);
        for (var i = 0; i < nodes.Length; i++)
        {
            previous[nodes[i].Id] = (nodes[i], nodeBounds[i], i);
        }

        nodes = [.. document.Nodes];
        nodeBounds = Array.ConvertAll(nodes, NodeBounds);
        nodeGrid.Clear();
        var lastIndex = NoIndex;
        for (var i = 0; i < nodes.Length; i++)
        {
            nodeGrid.Insert(i, nodeBounds[i]);
            if (!previous.Remove(nodes[i].Id, out var old))
            {
                MarkNodeChanged(nodes[i].Id, nodeBounds[i]);
                continue;
            }

            everythingChanged |= old.Index < lastIndex;
            lastIndex = old.Index;
            if (!ReferenceEquals(old.Node, nodes[i]))
            {
                MarkNodeChanged(nodes[i].Id, old.Bounds);
                MarkNodeChanged(nodes[i].Id, nodeBounds[i]);
            }
        }

        foreach (var (id, removed) in previous)
        {
            MarkNodeChanged(id, removed.Bounds);
        }

        nodeOrderVersion = document.NodeOrderVersion;
    }

    private void MarkNodeChanged(string id, GeoRect bounds)
    {
        changedNodes.Add(new SpatialNodeChange(id, bounds));
        changedNodeIds.Add(id);
    }
}
