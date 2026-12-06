using CGrapher.Core.Geometry;

namespace CGrapher.Core.Model;

/// <summary>One end of a wire: attached to a node port or loose at a world point.</summary>
public abstract record DiagramWireEnd
{
    private DiagramWireEnd()
    {
    }

    /// <summary>Attached node id, or null for a loose end.</summary>
    public string? AttachedNodeId => this is Attached attached ? attached.NodeId : null;

    /// <summary>End fixed to a node; a null side picks the facing side automatically.</summary>
    public sealed record Attached(string NodeId, DiagramPortSide? Side) : DiagramWireEnd;

    /// <summary>End floating at a world point.</summary>
    public sealed record Loose(GeoPoint Point) : DiagramWireEnd;
}
