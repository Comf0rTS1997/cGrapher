namespace CGrapher.Core.Spatial;

/// <summary>What one index refresh changed: nodes by old and new box, and wires by old and new route (so a long wire marks only the ground it runs over); Everything means the whole drawing may have changed.</summary>
public sealed class SpatialChangedEventArgs(IReadOnlyList<SpatialNodeChange> nodes, IReadOnlyList<SpatialWireEntry> wires, bool everything) : EventArgs
{
    /// <summary>Old and new boxes of the nodes that changed, were added or went away.</summary>
    public IReadOnlyList<SpatialNodeChange> Nodes { get; } = nodes;

    /// <summary>Old and new routes of the wires that changed, were added or went away.</summary>
    public IReadOnlyList<SpatialWireEntry> Wires { get; } = wires;

    public bool Everything { get; } = everything;
}
