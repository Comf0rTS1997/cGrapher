namespace CGrapher.Core.Interaction;

/// <summary>Select-tool press target, in the design's precedence order.</summary>
internal enum CanvasHitKind
{
    Canvas,
    CornerHandle,
    WireEnd,
    SectionTitle,
    Port,
    Node,
    Wire,
    SectionBody,
}
