using System.Numerics;
using CGrapher.Core.Geometry;
using CGrapher.Core.Model;
using CGrapher.Core.Spatial;
using Microsoft.Graphics.Canvas;
using Microsoft.Graphics.Canvas.Geometry;
using Windows.Foundation;

namespace CGrapher.App.Canvas;

internal sealed partial class CanvasRenderer
{
    private const float OpaqueLayer = 1;
    private const float StrokeWidth = (float)ShapeMetrics.StrokeWidth;
    private const float MissingImageStrokeWidth = 1;

    // Text between geometry makes Direct2D flush its batch, so labels nothing covers are drawn together after the shapes.
    private readonly List<DiagramNode> deferredNodeLabels = [];

    // Reused every frame so queries allocate nothing; the label query runs inside the visible-node loop, so it has a list of its own.
    private readonly List<DiagramNode> visibleNodes = [];
    private readonly List<DiagramNode> nodesUnderLabel = [];

    private void DrawShapes(CanvasDrawingSession session, CanvasFrame frame, Matrix3x2 world)
    {
        deferredNodeLabels.Clear();
        try
        {
            scene.NodesIn(frame.Visible, visibleNodes);
            foreach (var node in visibleNodes)
            {
                if (node.IsSection)
                {
                    continue;
                }

                var bounds = SpatialIndex.NodeBounds(node);
                if (!bounds.Intersects(frame.Visible))
                {
                    continue;
                }

                var clip = scene.ClipOf(node);
                session.Transform = world;
                ClipToSections(session, clip, bounds.Inflate(StrokeWidth / 2));
                session.Transform = Matrix3x2.CreateTranslation((float)node.X, (float)node.Y) * world;
                DrawShape(session, frame, node, clip);
            }
        }
        finally
        {
            // Layers belong to this session, so none may outlive it even when drawing fails.
            CloseSectionClips(0);
        }

        foreach (var node in deferredNodeLabels)
        {
            session.Transform = Matrix3x2.CreateTranslation((float)node.X, (float)node.Y) * world;
            DrawNodeLabel(session, frame, node);
        }

        session.Transform = world;
    }

    // Node-local drawing: the session transform already places the node.
    private void DrawShape(CanvasDrawingSession session, CanvasFrame frame, DiagramNode node, CanvasSectionClip clip)
    {
        DrawShapeBody(session, frame, node);
        if (node.Label.Length == 0 || node.Id == frame.EditingId)
        {
            return;
        }

        if (CanDeferLabel(node, clip))
        {
            deferredNodeLabels.Add(node);
            return;
        }

        DrawNodeLabel(session, frame, node);
    }

    // Drawing the label later changes nothing when no clip cuts it and no shape above this one reaches into it.
    private bool CanDeferLabel(DiagramNode node, CanvasSectionClip clip)
    {
        var label = ShapeLayout.LabelBox(node).Offset(node.X, node.Y).Inflate(StrokeWidth);
        if (clip.Clips(label))
        {
            return false;
        }

        scene.NodesIn(label, nodesUnderLabel);
        for (var i = nodesUnderLabel.Count - 1; i >= 0; i--)
        {
            if (!nodesUnderLabel[i].IsSection)
            {
                return ReferenceEquals(nodesUnderLabel[i], node);
            }
        }

        return false;
    }

    private void DrawNodeLabel(CanvasDrawingSession session, CanvasFrame frame, DiagramNode node)
    {
        var box = ShapeLayout.LabelBox(node);
        var layout = resources.Text.NodeLabel(node, box, frame.TextMetrics);
        session.DrawTextLayout(layout, new Vector2((float)box.X, (float)box.Y), frame.Colors.TextColor(node.TextStyle.TextColor, frame.Colors.TextPrimary));
    }

    private void DrawShapeBody(CanvasDrawingSession session, CanvasFrame frame, DiagramNode node)
    {
        var outline = resources.Geometry.Outline(node);
        var swatch = frame.Colors.Swatch(node.Color);
        var stroke = CanvasColors.FromRgb(swatch.Stroke);
        var isText = node.Kind == DiagramNodeKind.Text;
        if (!isText)
        {
            session.FillGeometry(outline.Shape, CanvasColors.FromRgb(swatch.Fill));
        }

        DrawNodeImage(session, frame.Colors, node, outline.Shape);
        if (!isText)
        {
            session.DrawGeometry(outline.Shape, stroke, StrokeWidth);
        }

        if (outline.Rim is { } rim)
        {
            session.DrawGeometry(rim, stroke, StrokeWidth);
        }
    }

    private void DrawNodeImage(CanvasDrawingSession session, CanvasColors colors, DiagramNode node, CanvasGeometry shape)
    {
        if (node.ImageId is not { } imageId)
        {
            return;
        }

        if (resources.Images.Get(scene.Document, imageId) is not { } bitmap)
        {
            if (resources.Images.IsMissing(scene.Document, imageId))
            {
                DrawMissingImage(session, colors, node);
            }

            return;
        }

        var source = new Rect(new Point(), bitmap.Size);
        if (node.ImageMode == DiagramImageMode.Icon)
        {
            var box = ShapeLayout.IconBox(node.Width, node.Height);
            session.DrawImage(bitmap, CanvasImageFit.Meet(bitmap.Size, box), source, OpaqueLayer, CanvasImageInterpolation.HighQualityCubic);
            return;
        }

        using (session.CreateLayer(OpaqueLayer, shape))
        {
            var destination = new Rect(0, 0, node.Width, node.Height);
            session.DrawImage(bitmap, destination, CanvasImageFit.Slice(bitmap.Size, destination), OpaqueLayer, CanvasImageInterpolation.HighQualityCubic);
        }
    }

    // A crossed-out box in the icon slot keeps a broken image visible, so the user can see which shape needs a new one.
    private void DrawMissingImage(CanvasDrawingSession session, CanvasColors colors, DiagramNode node)
    {
        var box = CanvasPathGeometry.ToRect(ShapeLayout.IconBox(node.Width, node.Height));
        var stroke = resources.Strokes.Screen;
        var (left, top, right, bottom) = ((float)box.Left, (float)box.Top, (float)box.Right, (float)box.Bottom);
        session.DrawRectangle(box, colors.TextSecondary, MissingImageStrokeWidth, stroke);
        session.DrawLine(left, top, right, bottom, colors.TextSecondary, MissingImageStrokeWidth, stroke);
        session.DrawLine(left, bottom, right, top, colors.TextSecondary, MissingImageStrokeWidth, stroke);
    }
}
