namespace CGrapher.Core.Interaction;

/// <summary>Select-tool press target, in the design's precedence order.</summary>
internal enum CanvasHitKind
{
    Canvas,
    CornerHandle,
    WireEnd,
    SectionTitle,
    Port,

    /// <summary>Invisible band along the outline of the lone selected node; near a corner it holds both sides.</summary>
    SideHandle,
    Node,
    Wire,
    SectionBody,
}
