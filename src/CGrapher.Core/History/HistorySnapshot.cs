using CGrapher.Core.Model;

namespace CGrapher.Core.History;

/// <summary>Immutable copy of the undoable content: nodes and wires (images are append-only and excluded).</summary>
public sealed class HistorySnapshot
{
    private readonly HistoryChunkList<DiagramNode> nodes;
    private readonly HistoryChunkList<DiagramWire> wires;

    private HistorySnapshot(HistoryChunkList<DiagramNode> nodes, HistoryChunkList<DiagramWire> wires)
    {
        this.nodes = nodes;
        this.wires = wires;
    }

    public IReadOnlyList<DiagramNode> Nodes => nodes;

    public IReadOnlyList<DiagramWire> Wires => wires;

    /// <summary>Captures the document; cheap because nodes and wires are immutable records.</summary>
    public static HistorySnapshot Capture(DiagramDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        return new HistorySnapshot(HistoryChunkList<DiagramNode>.Capture(document.Nodes, null), HistoryChunkList<DiagramWire>.Capture(document.Wires, null));
    }

    /// <summary>Captures the document sharing storage with an earlier snapshot wherever the content is unchanged, so long histories stay small.</summary>
    public static HistorySnapshot Capture(DiagramDocument document, HistorySnapshot previous)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(previous);
        return new HistorySnapshot(
            HistoryChunkList<DiagramNode>.Capture(document.Nodes, previous.nodes),
            HistoryChunkList<DiagramWire>.Capture(document.Wires, previous.wires));
    }

    /// <summary>True when both snapshots hold equal nodes and wires in the same order.</summary>
    public bool ContentEquals(HistorySnapshot other)
    {
        ArgumentNullException.ThrowIfNull(other);
        return ReferenceEquals(this, other) || (nodes.ContentEquals(other.nodes) && wires.ContentEquals(other.wires));
    }
}
