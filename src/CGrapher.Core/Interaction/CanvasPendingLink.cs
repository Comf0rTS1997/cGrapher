using CGrapher.Core.Geometry;
using CGrapher.Core.Model;
using CGrapher.Core.Routing;

namespace CGrapher.Core.Interaction;

/// <summary>New wire waiting in the shape picker: its source end, drop point and preview geometry.</summary>
internal sealed record CanvasPendingLink(DiagramWireEnd.Attached From, GeoPoint DropPoint, WireGeometry Geometry);
