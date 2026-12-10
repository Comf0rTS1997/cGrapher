using System.Numerics;
using CGrapher.Core.Geometry;
using CGrapher.Core.Interaction;
using CGrapher.Core.Model;
using CGrapher.Core.Spatial;
using Microsoft.Graphics.Canvas;

namespace CGrapher.App.Canvas;

/// <summary>Simplified world-space drawing of nodes, wires and selection outlines for the zoomed-out overview: fills and lines only, no text, arrowheads or images.</summary>
internal static class CanvasOverviewPainter
{
    private const float RoundedRadius = (float)ShapeMetrics.RoundedCornerRadius;
    private const float Half = (float)CanvasRatios.Half;

    // Text nodes have no fill, so a bar where their line of text sits stands in for it, as on the minimap.
    private const double TextBarHeightRatio = .3;
    private const double TextBarWidthRatio = .8;
    private const double TextBarOpacity = .6;

    // Elbow corners are a few pixels at this scale, so they become plain corners; curves keep a few segments.
    private const int CornerSegments = 1;
    private const int CurveSegments = 4;

    // Overlay pixel sizes are converted at the highest overview zoom, so recorded outlines never depend on the zoom.
    private static readonly double selectionInset = CanvasOverlayMetrics.SelectionInset / CanvasLevelOfDetail.DesignOverviewMaxZoom;
    private static readonly float selectionRadius = (float)(CanvasOverlayMetrics.SelectionCornerRadius / CanvasLevelOfDetail.DesignOverviewMaxZoom);

    // Plain capless lines take Direct2D's cheapest path, but dashes need one stroke along the route, so dashed wires draw the full drawing's cached path.
    public static void DrawWire(CanvasDrawingSession session, SpatialWireEntry entry, GeoRect area, CanvasFrame frame, CanvasDeviceResources resources)
    {
        var colors = frame.Colors;
        var wire = entry.Wire;
        var color = CanvasColors.FromRgb(colors.Swatch(wire.Color).Stroke);
        var width = (float)wire.Width;
        if (wire.Dashed)
        {
            resources.Geometry.Wire(entry, frame.TextMetrics).Stroke(session, color, width, resources.Strokes.RoundDashed, area);
            return;
        }

        var segments = wire.Routing == DiagramRouting.Curved ? CurveSegments : CornerSegments;
        foreach (var figure in entry.Geometry.Path.Flatten(segments))
        {
            for (var i = 1; i < figure.Count; i++)
            {
                session.DrawLine(CanvasPathGeometry.ToVector(figure[i - 1]), CanvasPathGeometry.ToVector(figure[i]), color, width);
            }
        }
    }

    /// <summary>Fills the node's shape; a node its sections clip fills only the part inside their boxes.</summary>
    public static void DrawNode(CanvasDrawingSession session, DiagramNode node, CanvasSectionClip clip, CanvasColors colors, CanvasDeviceResources resources)
    {
        if (node.Kind == DiagramNodeKind.Text)
        {
            DrawTextBar(session, node, clip, colors);
            return;
        }

        var fill = CanvasColors.FromRgb(colors.Swatch(node.Color).Fill);
        if (clip.Clips(node.Bounds))
        {
            if (clip.VisiblePart(node.Bounds) is { } visible)
            {
                session.FillRectangle(CanvasPathGeometry.ToRect(visible), fill);
            }

            return;
        }

        var rect = CanvasPathGeometry.ToRect(node.Bounds);
        switch (node.Kind)
        {
            case DiagramNodeKind.Ellipse:
                session.FillEllipse(CanvasPathGeometry.ToVector(node.Center), (float)node.Width * Half, (float)node.Height * Half, fill);
                break;
            case DiagramNodeKind.RoundedRectangle:
                session.FillRoundedRectangle(rect, RoundedRadius, RoundedRadius, fill);
                break;
            case DiagramNodeKind.Rectangle or DiagramNodeKind.Cylinder:
                session.FillRectangle(rect, fill);
                break;
            default:
                session.FillGeometry(resources.Geometry.Outline(node).Shape, new Vector2((float)node.X, (float)node.Y), fill);
                break;
        }
    }

    public static void DrawSelection(CanvasDrawingSession session, DiagramNode node, CanvasColors colors, CanvasStrokeStyles strokes)
    {
        var box = CanvasPathGeometry.ToRect(node.Bounds.Inflate(selectionInset));
        session.DrawRoundedRectangle(box, selectionRadius, selectionRadius, colors.Accent, CanvasRenderer.OutlineWidth, strokes.Screen);
    }

    private static void DrawTextBar(CanvasDrawingSession session, DiagramNode node, CanvasSectionClip clip, CanvasColors colors)
    {
        if (node.Label.Length == 0)
        {
            return;
        }

        var width = node.Width * TextBarWidthRatio;
        var height = node.Height * TextBarHeightRatio;
        var bar = new GeoRect(node.Center.X - (width * Half), node.Center.Y - (height * Half), width, height);
        if (clip.VisiblePart(bar) is { } visible)
        {
            var color = CanvasColors.WithOpacity(colors.TextColor(node.TextStyle.TextColor, colors.TextPrimary), TextBarOpacity);
            session.FillRectangle(CanvasPathGeometry.ToRect(visible), color);
        }
    }
}
