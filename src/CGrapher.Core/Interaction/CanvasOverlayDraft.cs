using CGrapher.Core.Geometry;
using CGrapher.Core.Model;

namespace CGrapher.Core.Interaction;

/// <summary>Dashed outline of the node being drawn; render it with <see cref="ShapeOutline"/> for the kind.</summary>
public readonly record struct CanvasOverlayDraft(DiagramNodeKind Kind, GeoRect Bounds);
