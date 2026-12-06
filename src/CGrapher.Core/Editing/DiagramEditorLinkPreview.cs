using CGrapher.Core.Model;
using CGrapher.Core.Routing;

namespace CGrapher.Core.Editing;

/// <summary>Wire being dragged: the snapped target (if any), the end it would create and its preview geometry.</summary>
public sealed record DiagramEditorLinkPreview(string? TargetNodeId, DiagramPortSide? TargetSide, DiagramWireEnd ProposedEnd, WireGeometry Geometry);
