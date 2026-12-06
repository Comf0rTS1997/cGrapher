using System.Numerics;
using Microsoft.Graphics.Canvas;
using Microsoft.UI;
using Windows.Foundation;
using Windows.UI;

namespace CGrapher.App.Canvas;

/// <summary>Minimap drawing of the document, captured on the UI thread in minimap coordinates so a worker thread can rasterize it.</summary>
internal sealed class CanvasMinimapContent
{
    private const float SectionRadius = 3;
    private const float ShapeRadius = 1.5f;
    private const float LineWidth = 1;

    private readonly List<(Rect Rect, Color Fill, Color Stroke)> sections = [];
    private readonly List<(Vector2 Start, Vector2 End, Color Color)> wires = [];
    private readonly List<(Rect Rect, Color Fill, Color? Stroke)> shapes = [];

    public void AddSection(Rect rect, Color fill, Color stroke) => sections.Add((rect, fill, stroke));

    public void AddWire(Vector2 start, Vector2 end, Color color) => wires.Add((start, end, color));

    /// <summary>A shape filled and outlined, or a text bar (fill only) when no stroke is given.</summary>
    public void AddShape(Rect rect, Color fill, Color? stroke) => shapes.Add((rect, fill, stroke));

    /// <summary>Rasterizes the captured drawing; safe on any thread, since it touches only this snapshot and the device.</summary>
    public CanvasRenderTarget Render(CanvasDevice device, Size size, float dpi)
    {
        var target = new CanvasRenderTarget(device, (float)size.Width, (float)size.Height, dpi);
        using var session = target.CreateDrawingSession();
        session.Clear(Colors.Transparent);
        foreach (var (rect, fill, stroke) in sections)
        {
            session.FillRoundedRectangle(rect, SectionRadius, SectionRadius, fill);
            session.DrawRoundedRectangle(rect, SectionRadius, SectionRadius, stroke, LineWidth);
        }

        foreach (var (start, end, color) in wires)
        {
            session.DrawLine(start, end, color, LineWidth);
        }

        foreach (var (rect, fill, stroke) in shapes)
        {
            session.FillRoundedRectangle(rect, ShapeRadius, ShapeRadius, fill);
            if (stroke is { } outline)
            {
                session.DrawRoundedRectangle(rect, ShapeRadius, ShapeRadius, outline, LineWidth);
            }
        }

        return target;
    }
}
