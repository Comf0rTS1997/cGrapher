using CGrapher.Core.Model;

namespace CGrapher.Core.Export;

/// <summary>Objects one export draws: sections outermost first, other nodes and wires in z-order.</summary>
internal sealed record ExportSceneContent(IReadOnlyList<DiagramNode> Sections, IReadOnlyList<DiagramNode> Shapes, IReadOnlyList<DiagramWire> Wires);
