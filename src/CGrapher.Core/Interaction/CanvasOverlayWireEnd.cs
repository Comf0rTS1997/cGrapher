using CGrapher.Core.Geometry;
using CGrapher.Core.Model;

namespace CGrapher.Core.Interaction;

/// <summary>Draggable end handle of the selected wire in world units.</summary>
public readonly record struct CanvasOverlayWireEnd(DiagramWireEndRole Role, GeoPoint Center, double Radius);
