using Microsoft.Graphics.Canvas.Geometry;

namespace CGrapher.App.Canvas;

/// <summary>Node outline in node-local coordinates plus the cylinder's front rim.</summary>
internal sealed class CanvasNodeOutline(CanvasGeometry shape, CanvasGeometry? rim) : IDisposable
{
    public CanvasGeometry Shape { get; } = shape;

    public CanvasGeometry? Rim { get; } = rim;

    public void Dispose()
    {
        Shape.Dispose();
        Rim?.Dispose();
    }
}
