namespace CGrapher.Core.Model;

/// <summary>Diagram content (z-ordered nodes, wires, append-only images, custom colours); edit it through the editor.</summary>
public sealed class DiagramDocument
{
    public const string NodeIdPrefix = "n";
    public const string WireIdPrefix = "w";
    public const string ImageIdPrefix = "i";
    public const int CustomColorLimit = 16;

    private const int NotFound = -1;

    private readonly List<DiagramNode> nodes = [];
    private readonly Dictionary<string, int> nodeIndex = new(StringComparer.Ordinal);
    private readonly List<DiagramWire> wires = [];
    private readonly Dictionary<string, int> wireIndex = new(StringComparer.Ordinal);
    private readonly Dictionary<string, DiagramImage> images = new(StringComparer.Ordinal);
    private readonly List<DiagramColor> customColors = [];
    private readonly DiagramIdGenerator ids = new();

    /// <summary>Nodes in z-order, bottom first.</summary>
    public IReadOnlyList<DiagramNode> Nodes => nodes;

    /// <summary>Advances with every node or wire change, so caches built from the content know when to rebuild.</summary>
    internal int ContentVersion { get; private set; }

    /// <summary>Advances when nodes are added, removed or reordered, or a node becomes or stops being a section.</summary>
    internal int NodeOrderVersion { get; private set; }

    /// <summary>Advances when the section hierarchy may have changed: with every node order change and every parent link change.</summary>
    internal int HierarchyVersion { get; private set; }

    /// <summary>Advances when a section record changes or the node order changes; re-parenting or moving shapes leaves it alone.</summary>
    internal int SectionVersion { get; private set; }

    /// <summary>Advances when wires are added, removed or reordered.</summary>
    internal int WireOrderVersion { get; private set; }

    /// <summary>Wires in z-order, bottom first.</summary>
    public IReadOnlyList<DiagramWire> Wires => wires;

    public IReadOnlyDictionary<string, DiagramImage> Images => images;

    /// <summary>Recently added custom colours, oldest first.</summary>
    public IReadOnlyList<DiagramColor> CustomColors => customColors;

    public DiagramNode? FindNode(string id) => nodeIndex.TryGetValue(id, out var index) ? nodes[index] : null;

    public DiagramNode GetNode(string id) => FindNode(id) ?? throw new KeyNotFoundException($"Node '{id}' does not exist.");

    public DiagramWire? FindWire(string id) => wireIndex.TryGetValue(id, out var index) ? wires[index] : null;

    public DiagramWire GetWire(string id) => FindWire(id) ?? throw new KeyNotFoundException($"Wire '{id}' does not exist.");

    /// <summary>True when a node or wire with the id exists.</summary>
    public bool ContainsObject(string id) => nodeIndex.ContainsKey(id) || wireIndex.ContainsKey(id);

    /// <summary>Z-order position of the wire, or -1 when no wire has the id.</summary>
    internal int WireIndexOf(string id) => wireIndex.TryGetValue(id, out var index) ? index : NotFound;

    internal string NextNodeId() => NextId(NodeIdPrefix);

    internal string NextWireId() => NextId(WireIdPrefix);

    internal string NextImageId() => NextId(ImageIdPrefix);

    internal void AddNode(DiagramNode node)
    {
        EnsureNewId(node.Id);
        nodeIndex.Add(node.Id, nodes.Count);
        nodes.Add(node);
        NodeOrderChanged();
    }

    internal void ReplaceNode(DiagramNode node)
    {
        if (!nodeIndex.TryGetValue(node.Id, out var index))
        {
            throw new KeyNotFoundException($"Node '{node.Id}' does not exist.");
        }

        ReplaceNodeAt(index, node);
    }

    /// <summary>Replaces all nodes, keeping the given order as the new z-order; the same ids in the same order only replace the records that differ.</summary>
    internal void SetNodes(IReadOnlyList<DiagramNode> ordered)
    {
        if (HasSameIds(nodes, ordered, node => node.Id))
        {
            for (var i = 0; i < ordered.Count; i++)
            {
                if (!ReferenceEquals(nodes[i], ordered[i]))
                {
                    ReplaceNodeAt(i, ordered[i]);
                }
            }

            return;
        }

        nodes.Clear();
        nodes.AddRange(ordered);
        RebuildIndex(nodes, nodeIndex, node => node.Id);
        NodeOrderChanged();
    }

    internal void RemoveNodes(IReadOnlySet<string> removedIds)
    {
        if (nodes.RemoveAll(node => removedIds.Contains(node.Id)) > 0)
        {
            RebuildIndex(nodes, nodeIndex, node => node.Id);
            NodeOrderChanged();
        }
    }

    internal void AddWire(DiagramWire wire)
    {
        EnsureNewId(wire.Id);
        wireIndex.Add(wire.Id, wires.Count);
        wires.Add(wire);
        WireOrderChanged();
    }

    internal void ReplaceWire(DiagramWire wire)
    {
        if (!wireIndex.TryGetValue(wire.Id, out var index))
        {
            throw new KeyNotFoundException($"Wire '{wire.Id}' does not exist.");
        }

        wires[index] = wire;
        ContentVersion++;
    }

    /// <summary>Replaces all wires, keeping the given order as the new z-order; the same ids in the same order only replace the records that differ.</summary>
    internal void SetWires(IReadOnlyList<DiagramWire> ordered)
    {
        if (HasSameIds(wires, ordered, wire => wire.Id))
        {
            for (var i = 0; i < ordered.Count; i++)
            {
                if (!ReferenceEquals(wires[i], ordered[i]))
                {
                    wires[i] = ordered[i];
                    ContentVersion++;
                }
            }

            return;
        }

        wires.Clear();
        wires.AddRange(ordered);
        RebuildIndex(wires, wireIndex, wire => wire.Id);
        WireOrderChanged();
    }

    internal void RemoveWires(Predicate<DiagramWire> match)
    {
        if (wires.RemoveAll(match) > 0)
        {
            RebuildIndex(wires, wireIndex, wire => wire.Id);
            WireOrderChanged();
        }
    }

    /// <summary>Adds an image; the store is append-only so undo never loses image data.</summary>
    internal void AddImage(DiagramImage image)
    {
        if (!images.TryAdd(image.Id, image))
        {
            throw new InvalidOperationException($"Image '{image.Id}' already exists.");
        }

        ids.Observe(image.Id);
    }

    internal void SetCustomColors(IEnumerable<DiagramColor> colors)
    {
        customColors.Clear();
        customColors.AddRange(colors);
        TrimCustomColors();
    }

    /// <summary>Appends a custom colour unless present, dropping the oldest beyond the limit.</summary>
    internal bool AddCustomColor(DiagramColor color)
    {
        if (customColors.Contains(color))
        {
            return false;
        }

        customColors.Add(color);
        TrimCustomColors();
        return true;
    }

    /// <summary>Takes over another document's content and id sequence while keeping this instance.</summary>
    internal void ReplaceContents(DiagramDocument source)
    {
        if (ReferenceEquals(source, this))
        {
            return;
        }

        SetNodes(source.nodes);
        SetWires(source.wires);
        images.Clear();
        foreach (var image in source.images.Values)
        {
            images.Add(image.Id, image);
        }

        SetCustomColors(source.customColors);
        ids.Reset(source.ids.NextSequence);
    }

    /// <summary>Advances the id sequence past every existing id, as after loading a file.</summary>
    internal void ObserveExistingIds()
    {
        foreach (var id in nodeIndex.Keys.Concat(wireIndex.Keys).Concat(images.Keys))
        {
            ids.Observe(id);
        }
    }

    private static void RebuildIndex<T>(List<T> items, Dictionary<string, int> index, Func<T, string> idOf)
    {
        index.Clear();
        for (var i = 0; i < items.Count; i++)
        {
            if (!index.TryAdd(idOf(items[i]), i))
            {
                throw new InvalidOperationException($"Duplicate id '{idOf(items[i])}'.");
            }
        }
    }

    private static bool HasSameIds<T>(List<T> current, IReadOnlyList<T> replacement, Func<T, string> idOf)
    {
        if (current.Count != replacement.Count)
        {
            return false;
        }

        for (var i = 0; i < current.Count; i++)
        {
            if (!ReferenceEquals(current[i], replacement[i]) && idOf(current[i]) != idOf(replacement[i]))
            {
                return false;
            }
        }

        return true;
    }

    private void ReplaceNodeAt(int index, DiagramNode node)
    {
        var previous = nodes[index];
        nodes[index] = node;
        ContentVersion++;
        if (previous.IsSection != node.IsSection)
        {
            NodeOrderChanged();
            return;
        }

        if (previous.ParentId != node.ParentId)
        {
            HierarchyVersion++;
        }

        if (node.IsSection)
        {
            SectionVersion++;
        }
    }

    private void NodeOrderChanged()
    {
        ContentVersion++;
        NodeOrderVersion++;
        HierarchyVersion++;
        SectionVersion++;
    }

    private void WireOrderChanged()
    {
        ContentVersion++;
        WireOrderVersion++;
    }

    private void EnsureNewId(string id)
    {
        ArgumentException.ThrowIfNullOrEmpty(id);
        if (ContainsObject(id))
        {
            throw new InvalidOperationException($"An object with id '{id}' already exists.");
        }
    }

    private string NextId(string prefix)
    {
        var id = ids.Next(prefix);
        while (ContainsObject(id) || images.ContainsKey(id))
        {
            id = ids.Next(prefix);
        }

        return id;
    }

    private void TrimCustomColors()
    {
        if (customColors.Count > CustomColorLimit)
        {
            customColors.RemoveRange(0, customColors.Count - CustomColorLimit);
        }
    }
}
