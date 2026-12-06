using System.Collections.Frozen;
using CGrapher.Core.Model;

namespace CGrapher.Core.Sections;

/// <summary>Section membership rules: queries are public, structural changes are made by the editor.</summary>
public sealed class SectionHierarchy
{
    /// <summary>Most ancestors a node may have: the editor never nests deeper, files nesting deeper are rejected and walks stop here.</summary>
    public const int MaxDepth = 64;

    private const int NoVersion = -1;

    private readonly DiagramDocument document;

    // Ids only, kept per document version: moves replace node records without touching the structure, so records are always read fresh.
    private readonly Dictionary<string, List<string>> children = new(StringComparer.Ordinal);
    private int childrenVersion = NoVersion;
    private string[] sectionIds = [];
    private int sectionIdsVersion = NoVersion;
    private string[] sectionIdsByDepth = [];
    private int sectionIdsByDepthVersion = NoVersion;
    private DiagramNode[] sectionNodes = [];
    private int sectionNodesVersion = NoVersion;

    public SectionHierarchy(DiagramDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        this.document = document;
    }

    /// <summary>All nodes nested under the node, breadth first in z-order.</summary>
    public IReadOnlyList<DiagramNode> Descendants(string nodeId)
    {
        var output = new List<DiagramNode>();
        HashSet<string> seen = [nodeId];
        AppendDescendants(nodeId, seen, output);
        return output;
    }

    /// <summary>Each root followed by everything nested under it, without duplicates, in the order of <see cref="Subtrees"/>.</summary>
    public IReadOnlyList<DiagramNode> WithDescendants(IEnumerable<DiagramNode> roots)
    {
        ArgumentNullException.ThrowIfNull(roots);
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var output = new List<DiagramNode>();
        foreach (var root in roots)
        {
            if (!seen.Add(root.Id))
            {
                continue;
            }

            output.Add(root);
            if (root.IsSection)
            {
                AppendDescendants(root.Id, seen, output);
            }
        }

        return output;
    }

    /// <summary>Each root followed by everything nested under it; a node reached twice stays with the first root.</summary>
    public IReadOnlyList<IReadOnlyList<DiagramNode>> Subtrees(IEnumerable<DiagramNode> roots)
    {
        ArgumentNullException.ThrowIfNull(roots);
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var subtrees = new List<IReadOnlyList<DiagramNode>>();
        foreach (var root in roots)
        {
            if (!seen.Add(root.Id))
            {
                continue;
            }

            var subtree = new List<DiagramNode> { root };
            if (root.IsSection)
            {
                AppendDescendants(root.Id, seen, subtree);
            }

            subtrees.Add(subtree);
        }

        return subtrees;
    }

    /// <summary>Most levels nested below any of the nodes: 0 when none of them contains anything.</summary>
    public int HeightOf(IEnumerable<DiagramNode> nodes)
    {
        ArgumentNullException.ThrowIfNull(nodes);
        var sections = nodes.Where(node => node.IsSection).ToArray();
        return sections.Length == 0 ? 0 : sections.Max(section => HeightBelow(section.Id));
    }

    /// <summary>Number of ancestors, capped at <see cref="MaxDepth"/>.</summary>
    public int DepthOf(DiagramNode node)
    {
        ArgumentNullException.ThrowIfNull(node);
        var depth = 0;
        var parentId = node.ParentId;
        while (parentId is not null && depth < MaxDepth)
        {
            depth++;
            parentId = document.FindNode(parentId)?.ParentId;
        }

        return depth;
    }

    /// <summary>Sections outermost first (ties keep z-order), which is also their draw order.</summary>
    public IReadOnlyList<DiagramNode> SectionsByDepth()
    {
        if (sectionIdsByDepthVersion != document.HierarchyVersion)
        {
            sectionIdsByDepth = SectionIds()
                .Select((id, index) => (Id: id, Index: index, Depth: DepthOf(document.GetNode(id))))
                .OrderBy(entry => entry.Depth)
                .ThenBy(entry => entry.Index)
                .Select(entry => entry.Id)
                .ToArray();
            sectionIdsByDepthVersion = document.HierarchyVersion;
        }

        return Array.ConvertAll(sectionIdsByDepth, document.GetNode);
    }

    /// <summary>Innermost section that should own the node (shapes by centre, sections by full containment) and still has room for its nesting.</summary>
    public DiagramNode? SectionFor(DiagramNode node, IReadOnlySet<string> excludedIds)
    {
        ArgumentNullException.ThrowIfNull(node);
        ArgumentNullException.ThrowIfNull(excludedIds);
        var deepestOwner = MaxDepth - 1 - HeightOf([node]);
        DiagramNode? best = null;
        foreach (var section in SectionNodes())
        {
            if (section.Id == node.Id || excludedIds.Contains(section.Id))
            {
                continue;
            }

            var inside = node.IsSection
                ? section.Bounds.Contains(node.Bounds) && section.Bounds.Area > node.Bounds.Area
                : section.Bounds.Contains(node.Center);
            if (inside && (best is null || section.Bounds.Area < best.Bounds.Area) && DepthOf(section) <= deepestOwner)
            {
                best = section;
            }
        }

        return best;
    }

    /// <summary>Selected nodes without a selected ancestor, in z-order; moving these carries their descendants.</summary>
    public IReadOnlyList<DiagramNode> SelectionRoots(IReadOnlySet<string> selectedIds)
    {
        ArgumentNullException.ThrowIfNull(selectedIds);
        return document.Nodes.Where(node => selectedIds.Contains(node.Id) && !HasSelectedAncestor(node, selectedIds)).ToArray();
    }

    /// <summary>Assigns the node to the innermost section that should own it, never to its own descendants.</summary>
    internal void AutoParent(string nodeId)
    {
        var node = document.GetNode(nodeId);
        IReadOnlySet<string> excluded = node.IsSection
            ? Descendants(nodeId).Select(descendant => descendant.Id).ToHashSet(StringComparer.Ordinal)
            : FrozenSet<string>.Empty;
        SetParent(node, SectionFor(node, excluded)?.Id);
    }

    /// <summary>After a section is drawn or resized: release children that left it and adopt siblings now fully inside that fit its nesting room.</summary>
    internal void AdoptInto(string sectionId)
    {
        AutoParent(sectionId);
        var section = document.GetNode(sectionId);
        var childDepth = DepthOf(section) + 1;
        for (var i = 0; i < document.Nodes.Count; i++)
        {
            var node = document.Nodes[i];
            if (node.Id == section.Id)
            {
                continue;
            }

            if (node.ParentId == section.Id)
            {
                var stillInside = node.IsSection ? section.Bounds.Contains(node.Bounds) : section.Bounds.Contains(node.Center);
                if (!stillInside)
                {
                    AutoParent(node.Id);
                }
            }
            else if (node.ParentId == section.ParentId && section.Bounds.Contains(node.Bounds) && FitsAtDepth(childDepth, [node]))
            {
                SetParent(node, section.Id);
            }
        }
    }

    /// <summary>True when the nodes can be wrapped in a new section under the parent without nesting deeper than <see cref="MaxDepth"/>.</summary>
    internal bool CanWrap(string? parentId, IReadOnlyList<DiagramNode> nodes)
    {
        var sectionDepth = parentId is null ? 0 : DepthOf(document.GetNode(parentId)) + 1;
        return FitsAtDepth(sectionDepth + 1, nodes);
    }

    /// <summary>Recomputes every parent geometrically, as for files saved without parent ids.</summary>
    internal void ReparentAll()
    {
        for (var i = 0; i < document.Nodes.Count; i++)
        {
            AutoParent(document.Nodes[i].Id);
        }
    }

    /// <summary>Removes the objects; sections take their contents along and wires lose detached ends with them.</summary>
    internal IReadOnlySet<string> RemoveNodes(IEnumerable<string> ids)
    {
        ArgumentNullException.ThrowIfNull(ids);
        var removed = new HashSet<string>(ids, StringComparer.Ordinal);
        foreach (var id in removed.ToArray())
        {
            if (document.FindNode(id) is { IsSection: true })
            {
                AppendDescendants(id, removed, []);
            }
        }

        document.RemoveNodes(removed);
        document.RemoveWires(wire => removed.Contains(wire.Id) || IsAttachedToAny(wire.From, removed) || IsAttachedToAny(wire.To, removed));
        return removed;
    }

    private static bool IsAttachedToAny(DiagramWireEnd end, IReadOnlySet<string> nodeIds) =>
        end.AttachedNodeId is { } nodeId && nodeIds.Contains(nodeId);

    private void AppendDescendants(string rootId, HashSet<string> seen, List<DiagramNode> output)
    {
        var childIds = Children();
        var queue = new Queue<string>();
        queue.Enqueue(rootId);
        while (queue.TryDequeue(out var parentId))
        {
            if (!childIds.TryGetValue(parentId, out var kids))
            {
                continue;
            }

            foreach (var childId in kids)
            {
                if (seen.Add(childId))
                {
                    output.Add(document.GetNode(childId));
                    queue.Enqueue(childId);
                }
            }
        }
    }

    private int HeightBelow(string rootId)
    {
        HashSet<string> seen = [rootId];
        List<string> level = [rootId];
        var height = 0;
        while (NextLevel(level, seen) is { Count: > 0 } next)
        {
            height++;
            level = next;
        }

        return height;
    }

    private List<string> NextLevel(List<string> level, HashSet<string> seen)
    {
        var childIds = Children();
        var next = new List<string>();
        foreach (var parentId in level)
        {
            if (!childIds.TryGetValue(parentId, out var kids))
            {
                continue;
            }

            foreach (var kid in kids)
            {
                if (seen.Add(kid))
                {
                    next.Add(kid);
                }
            }
        }

        return next;
    }

    private bool FitsAtDepth(int depth, IEnumerable<DiagramNode> nodes) => depth + HeightOf(nodes) <= MaxDepth;

    /// <summary>Child ids per parent id in z-order, rebuilt only after nodes were added, removed, reordered or re-parented.</summary>
    private Dictionary<string, List<string>> Children()
    {
        if (childrenVersion == document.HierarchyVersion)
        {
            return children;
        }

        children.Clear();
        foreach (var node in document.Nodes)
        {
            if (node.ParentId is null)
            {
                continue;
            }

            if (!children.TryGetValue(node.ParentId, out var list))
            {
                list = [];
                children.Add(node.ParentId, list);
            }

            list.Add(node.Id);
        }

        childrenVersion = document.HierarchyVersion;
        return children;
    }

    /// <summary>Section ids in z-order, so membership checks visit the sections rather than every node.</summary>
    private string[] SectionIds()
    {
        if (sectionIdsVersion != document.NodeOrderVersion)
        {
            sectionIds = document.Nodes.Where(node => node.IsSection).Select(node => node.Id).ToArray();
            sectionIdsVersion = document.NodeOrderVersion;
        }

        return sectionIds;
    }

    /// <summary>Current section records in z-order, rebuilt only when a section record changes, so a drop re-parenting many shapes reuses them.</summary>
    private DiagramNode[] SectionNodes()
    {
        if (sectionNodesVersion != document.SectionVersion)
        {
            sectionNodes = Array.ConvertAll(SectionIds(), document.GetNode);
            sectionNodesVersion = document.SectionVersion;
        }

        return sectionNodes;
    }

    private bool HasSelectedAncestor(DiagramNode node, IReadOnlySet<string> selectedIds)
    {
        var parentId = node.ParentId;
        for (var guard = 0; parentId is not null && guard < MaxDepth; guard++)
        {
            if (selectedIds.Contains(parentId))
            {
                return true;
            }

            parentId = document.FindNode(parentId)?.ParentId;
        }

        return false;
    }

    private void SetParent(DiagramNode node, string? parentId)
    {
        if (node.ParentId != parentId)
        {
            document.ReplaceNode(node.WithParent(parentId));
        }
    }
}
