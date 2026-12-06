using CGrapher.Core.Geometry;
using CGrapher.Core.Routing;
using Microsoft.Graphics.Canvas;
using Microsoft.Graphics.Canvas.Geometry;
using Windows.UI;

namespace CGrapher.App.Canvas;

/// <summary>Routed wire: Core geometry, its Win2D stroke path, arrowheads, culling bounds and, for long dashed routes, the route cut into pieces.</summary>
internal sealed class CanvasWireVisual(WireGeometry geometry, CanvasGeometry path, IReadOnlyList<CanvasGeometry> arrows, GeoRect bounds, CanvasDashedPieces? dashedPieces) : IDisposable
{
    public WireGeometry Geometry { get; } = geometry;

    public CanvasGeometry Path { get; } = path;

    public IReadOnlyList<CanvasGeometry> Arrows { get; } = arrows;

    public GeoRect Bounds { get; } = bounds;

    /// <summary>A long dashed route in pieces, so only the ones in view are dashed; null for other wires.</summary>
    public CanvasDashedPieces? DashedPieces { get; } = dashedPieces;

    /// <summary>Strokes the route in the style; a long dashed route draws only its pieces that reach the area, which continue one dash pattern.</summary>
    public void Stroke(CanvasDrawingSession session, Color color, float width, CanvasStrokeStyle style, GeoRect area)
    {
        if (DashedPieces is not { } dashed)
        {
            session.DrawGeometry(Path, color, width, style);
            return;
        }

        foreach (var (piece, pieceStyle, pieceBounds) in dashed.Pieces)
        {
            if (pieceBounds.Intersects(area))
            {
                session.DrawGeometry(piece, color, width, pieceStyle);
            }
        }
    }

    public void Dispose()
    {
        Path.Dispose();
        foreach (var arrow in Arrows)
        {
            arrow.Dispose();
        }

        DashedPieces?.Dispose();
    }
}
