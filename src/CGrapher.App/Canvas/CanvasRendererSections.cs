using CGrapher.Core.Sections;
using Microsoft.Graphics.Canvas;

namespace CGrapher.App.Canvas;

internal sealed partial class CanvasRenderer
{
    // Drawn with the screen stroke style, so the outline stays a hairline however far the canvas zooms.
    private const float SectionStrokeWidth = 1;

    private void DrawSections(CanvasDrawingSession session, CanvasFrame frame)
    {
        var radius = (float)SectionMetrics.CornerRadius;
        foreach (var section in frame.Sections)
        {
            if (!section.Bounds.Intersects(frame.Visible))
            {
                continue;
            }

            var swatch = frame.Colors.Swatch(section.Color);
            var rect = CanvasPathGeometry.ToRect(section.Bounds);
            session.FillRoundedRectangle(rect, radius, radius, CanvasColors.WithOpacity(CanvasColors.FromRgb(swatch.Fill), SectionMetrics.FillOpacity));
            session.DrawRoundedRectangle(
                rect,
                radius,
                radius,
                CanvasColors.WithOpacity(CanvasColors.FromRgb(swatch.Stroke), SectionMetrics.StrokeOpacity),
                SectionStrokeWidth,
                resources.Strokes.Screen);
        }
    }
}
