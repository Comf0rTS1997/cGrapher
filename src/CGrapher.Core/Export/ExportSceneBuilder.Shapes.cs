using CGrapher.Core.Geometry;
using CGrapher.Core.Model;
using CGrapher.Core.Sections;
using Metrics = CGrapher.Core.Export.ExportCanvasMetrics;

namespace CGrapher.Core.Export;

public sealed partial class ExportSceneBuilder
{
    // Flattened curves can make bounds fall a hair short, so shapes this close to a section edge still get clipped.
    private const double ClipSafetyMargin = 1;

    private void AddShapes(List<ExportPrimitive> output, ExportSceneContext context, IReadOnlyList<DiagramNode> shapes)
    {
        foreach (var node in shapes)
        {
            var drawn = ShapePrimitives(context, node);
            if (drawn.Count > 0)
            {
                output.AddRange(ClipToSections(context.Document, node, drawn));
            }
        }
    }

    // A shape well inside its sections skips the group: the output stays simple and draws the same.
    private static IReadOnlyList<ExportPrimitive> ClipToSections(DiagramDocument document, DiagramNode node, IReadOnlyList<ExportPrimitive> drawn)
    {
        var clip = SectionClipPath.Of(document, node);
        if (clip.IsNone)
        {
            return drawn;
        }

        var drawnBounds = GeoRect.Union(drawn.Select(primitive => primitive.Bounds))!.Value;

        // A shape its sections hide completely draws nothing, so it must not widen the export area either.
        if (clip.Bounds!.Value.Intersection(drawnBounds) is null)
        {
            return [];
        }

        return clip.Contains(drawnBounds.Inflate(ClipSafetyMargin)) ? drawn : [new ExportClipGroupPrimitive(node.Id, clip, drawn)];
    }

    // Mirrors CanvasRendererShapes.DrawShape: fill, image, outline, cylinder rim, then label.
    private List<ExportPrimitive> ShapePrimitives(ExportSceneContext context, DiagramNode node)
    {
        var outline = ExportGeometry.Translate(ShapeOutline.Build(node), node.X, node.Y);
        var swatch = context.Swatch(node.Color);
        var stroke = ExportStroke.Plain(ExportColor.FromRgb(swatch.Stroke), ShapeMetrics.StrokeWidth);
        var image = ImagePrimitive(context, node, outline);
        var isText = node.Kind == DiagramNodeKind.Text;
        var output = new List<ExportPrimitive>();
        if (!isText)
        {
            // One element per shape keeps files simple; an image goes between fill and outline, which then split.
            output.Add(new ExportPathPrimitive(ExportPrimitiveRole.Shape, node.Id, outline, ExportColor.FromRgb(swatch.Fill), image is null ? stroke : null));
        }

        if (image is not null)
        {
            output.Add(image);
            if (!isText)
            {
                output.Add(new ExportPathPrimitive(ExportPrimitiveRole.ShapeOutline, node.Id, outline, null, stroke));
            }
        }

        if (node.Kind == DiagramNodeKind.Cylinder)
        {
            var rim = ExportGeometry.Translate(ShapeOutline.CylinderRim(node.Width, node.Height), node.X, node.Y);
            output.Add(new ExportPathPrimitive(ExportPrimitiveRole.CylinderRim, node.Id, rim, null, stroke));
        }

        if (node.Label.Length > 0)
        {
            output.Add(NodeLabel(context, node));
        }

        return output;
    }

    private static ExportPrimitive? ImagePrimitive(ExportSceneContext context, DiagramNode node, GeoPath outline)
    {
        if (node.ImageId is not { } imageId)
        {
            return null;
        }

        if (!context.Document.Images.TryGetValue(imageId, out var image) || DiagramImageFormat.ReadPixelSize(image.Data.Span, image.MimeType) is not { } size)
        {
            return MissingImagePlaceholder(context, node);
        }

        if (node.ImageMode == DiagramImageMode.Icon)
        {
            var box = ShapeLayout.IconBox(node.Width, node.Height).Offset(node.X, node.Y);
            return new ExportImagePrimitive(ExportPrimitiveRole.ShapeImage, node.Id, image, size.Width, size.Height, box, ExportImageFit.Meet, null);
        }

        return new ExportImagePrimitive(ExportPrimitiveRole.ShapeImage, node.Id, image, size.Width, size.Height, node.Bounds, ExportImageFit.Slice, outline);
    }

    // Mirrors CanvasRendererShapes.DrawMissingImage: a crossed-out box in the icon slot.
    private static ExportPathPrimitive MissingImagePlaceholder(ExportSceneContext context, DiagramNode node)
    {
        var box = ShapeLayout.IconBox(node.Width, node.Height).Offset(node.X, node.Y);
        var path = new GeoPathBuilder()
            .MoveTo(box.X, box.Y).LineTo(box.Right, box.Y).LineTo(box.Right, box.Bottom).LineTo(box.X, box.Bottom).Close()
            .MoveTo(box.X, box.Y).LineTo(box.Right, box.Bottom)
            .MoveTo(box.X, box.Bottom).LineTo(box.Right, box.Y)
            .Build();
        var stroke = ExportStroke.Plain(context.Colors.TextSecondary, Metrics.MissingImageStrokeWidth);
        return new ExportPathPrimitive(ExportPrimitiveRole.MissingImage, node.Id, path, null, stroke);
    }

    // Mirrors CanvasTextCache.NodeLabel: centred, wrapping, clipped to the label box, captions hanging from its top.
    private ExportTextPrimitive NodeLabel(ExportSceneContext context, DiagramNode node)
    {
        var box = ShapeLayout.LabelBox(node).Offset(node.X, node.Y);
        var size = node.Kind == DiagramNodeKind.Text ? Metrics.TextNodeFontSize : Metrics.ShapeFontSize;
        var font = LabelFont(size, node.TextStyle);
        var block = LayoutText(new ExportTextRequest(node.Label, font, box.Width, ExportTextWrapping.Wrap));
        var isCaption = node.ImageId is not null && node.ImageMode == DiagramImageMode.Fill;
        var top = isCaption ? box.Y : box.Y + ((box.Height - block.Height) * Half);
        var color = TextColor(node.TextStyle.TextColor, context.Colors.TextPrimary, context.Colors.Theme);
        var lines = Place(block, new GeoPoint(box.X, top), box.Width, ExportTextAlignment.Center);
        return new ExportTextPrimitive(ExportPrimitiveRole.ShapeLabel, node.Id, node.Label, font, color, ExportTextAlignment.Center, lines, box);
    }
}
