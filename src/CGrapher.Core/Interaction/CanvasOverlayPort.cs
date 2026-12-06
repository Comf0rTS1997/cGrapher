using CGrapher.Core.Geometry;
using CGrapher.Core.Model;

namespace CGrapher.Core.Interaction;

/// <summary>Port dot of the hovered or targeted node; the hot one is filled and larger.</summary>
public readonly record struct CanvasOverlayPort(DiagramPortSide Side, GeoPoint Center, double Radius, bool IsHot);
