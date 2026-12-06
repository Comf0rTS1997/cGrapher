using System.Numerics;
using CGrapher.Core.Geometry;
using CGrapher.Core.Interaction;
using Microsoft.Graphics.Canvas;
using Microsoft.Graphics.Canvas.Geometry;
using Windows.UI;

namespace CGrapher.App.Canvas;

internal sealed partial class CanvasRenderer
{
    // Overlay stroke widths in screen pixels, from the design's .ov-* rules.
    public const float OutlineWidth = 1.5f;
    private const float ThinWidth = 1;
    private const float BoldWidth = 2;

    // The overview records the selection outlines itself, so only the selection box is drawn here then.
    private void DrawOverlay(CanvasDrawingSession session, CanvasFrame frame, CanvasOverlay overlay, Matrix3x2 world, bool isOverview)
    {
        DrawLinkOverlay(session, frame.Colors, overlay);
        DrawSelectionOverlay(session, frame, overlay, isOverview);
        DrawHandleOverlay(session, frame.Colors, overlay);
        if (overlay.Draft is { } draft)
        {
            DrawDraft(session, frame.Colors, draft, world);
        }

        if (overlay.Marquee is { } marquee)
        {
            var rect = CanvasPathGeometry.ToRect(marquee);
            session.FillRectangle(rect, frame.Colors.AccentSoft);
            session.DrawRectangle(rect, frame.Colors.Accent, ThinWidth, resources.Strokes.Screen);
        }

        foreach (var guide in overlay.Guides)
        {
            session.DrawLine(CanvasPathGeometry.ToVector(guide.Start), CanvasPathGeometry.ToVector(guide.End), frame.Colors.Guide, ThinWidth, resources.Strokes.Screen);
        }
    }

    // Drawn before the selection so outlines and handles stay on top of connect and drop feedback.
    private void DrawLinkOverlay(CanvasDrawingSession session, CanvasColors colors, CanvasOverlay overlay)
    {
        var strokes = resources.Strokes;
        if (overlay.DropTarget is { } drop)
        {
            StrokeBox(session, drop, colors.Accent, BoldWidth, strokes.Screen);
        }

        if (overlay.LinkTarget is { } target)
        {
            FillBox(session, target, colors.AccentSoft);
            StrokeBox(session, target, colors.Accent, OutlineWidth, strokes.Screen);
        }

        if (overlay.LinkPath is { } link)
        {
            session.DrawGeometry(resources.Geometry.LinkPath(link), colors.Accent, BoldWidth, strokes.ScreenLink);
        }

        if (overlay.PendingPath is { } pending)
        {
            session.DrawGeometry(resources.Geometry.PendingPath(pending), colors.Accent, BoldWidth, strokes.ScreenLink);
        }

        if (overlay.PendingDrop is { } dot)
        {
            DrawDot(session, dot.Center, dot.Radius, colors.Accent, colors.Accent, OutlineWidth);
        }
    }

    private void DrawSelectionOverlay(CanvasDrawingSession session, CanvasFrame frame, CanvasOverlay overlay, bool isOverview)
    {
        var colors = frame.Colors;
        if (!isOverview)
        {
            foreach (var outline in overlay.SelectionOutlines)
            {
                if (outline.Bounds.Intersects(frame.Visible))
                {
                    StrokeBox(session, outline, colors.Accent, OutlineWidth, resources.Strokes.Screen);
                }
            }
        }

        if (overlay.SelectionBox is { } box)
        {
            StrokeBox(session, box, colors.Accent, ThinWidth, resources.Strokes.ScreenSelectionBox);
        }
    }

    private void DrawHandleOverlay(CanvasDrawingSession session, CanvasColors colors, CanvasOverlay overlay)
    {
        foreach (var handle in overlay.CornerHandles)
        {
            var box = new CanvasOverlayBox(handle.Bounds, handle.CornerRadius);
            FillBox(session, box, colors.Card);
            StrokeBox(session, box, colors.Accent, OutlineWidth, resources.Strokes.Screen);
        }

        foreach (var end in overlay.WireEndHandles)
        {
            DrawDot(session, end.Center, end.Radius, colors.Card, colors.Accent, BoldWidth);
        }

        foreach (var port in overlay.Ports)
        {
            DrawDot(session, port.Center, port.Radius, port.IsHot ? colors.Accent : colors.Card, colors.Accent, OutlineWidth);
        }
    }

    private void DrawDraft(CanvasDrawingSession session, CanvasColors colors, CanvasOverlayDraft draft, Matrix3x2 world)
    {
        var outline = resources.Geometry.Draft(draft.Kind, draft.Bounds.Width, draft.Bounds.Height).Shape;
        session.Transform = Matrix3x2.CreateTranslation((float)draft.Bounds.X, (float)draft.Bounds.Y) * world;
        session.FillGeometry(outline, colors.AccentSoft);
        session.DrawGeometry(outline, colors.Accent, OutlineWidth, resources.Strokes.ScreenDraft);
        session.Transform = world;
    }

    private void DrawDot(CanvasDrawingSession session, GeoPoint center, double radius, Color fill, Color stroke, float strokeWidth)
    {
        var point = CanvasPathGeometry.ToVector(center);
        session.FillCircle(point, (float)radius, fill);
        session.DrawCircle(point, (float)radius, stroke, strokeWidth, resources.Strokes.Screen);
    }

    private static void FillBox(CanvasDrawingSession session, CanvasOverlayBox box, Color color)
    {
        var radius = (float)box.CornerRadius;
        session.FillRoundedRectangle(CanvasPathGeometry.ToRect(box.Bounds), radius, radius, color);
    }

    private static void StrokeBox(CanvasDrawingSession session, CanvasOverlayBox box, Color color, float width, CanvasStrokeStyle style)
    {
        var radius = (float)box.CornerRadius;
        session.DrawRoundedRectangle(CanvasPathGeometry.ToRect(box.Bounds), radius, radius, color, width, style);
    }
}
