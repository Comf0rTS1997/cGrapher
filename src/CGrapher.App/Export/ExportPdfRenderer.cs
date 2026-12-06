using CGrapher.Core.Export;
using CGrapher.Core.Geometry;
using CGrapher.Pdf;

namespace CGrapher.App.Export;

/// <summary>Draws one export scene onto a PDF canvas whose transform maps world units to points.</summary>
internal sealed class ExportPdfRenderer
{
    private readonly PdfDocument document;
    private readonly PdfCanvas canvas;
    private readonly ExportPdfText text;
    private readonly ExportPdfImageSet images;
    private ExportColor placeholderColor;

    public ExportPdfRenderer(PdfDocument document, PdfCanvas canvas, ExportPdfText text, ExportPdfImageSet images)
    {
        this.document = document;
        this.canvas = canvas;
        this.text = text;
        this.images = images;
    }

    /// <summary>Draws every primitive in order, stopping between primitives when cancelled.</summary>
    public void Draw(ExportScene scene, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(scene);
        placeholderColor = ExportSceneColors.For(scene.Theme).TextSecondary;
        DrawAll(scene.Primitives, cancellationToken);
    }

    private void DrawAll(IEnumerable<ExportPrimitive> primitives, CancellationToken cancellationToken)
    {
        foreach (var primitive in primitives)
        {
            cancellationToken.ThrowIfCancellationRequested();
            DrawPrimitive(primitive, cancellationToken);
        }
    }

    private void DrawPrimitive(ExportPrimitive primitive, CancellationToken cancellationToken)
    {
        switch (primitive)
        {
            case ExportRectPrimitive rect:
                var box = rect.Rect;
                ExportPdfStyles.Paint(canvas, rect.Fill, rect.Stroke, target => AppendRoundedRect(target, box, rect.CornerRadius));
                break;
            case ExportPathPrimitive path:
                ExportPdfStyles.Paint(canvas, path.Fill, path.Stroke, target => ExportPdfPaths.Append(target, path.Path));
                break;
            case ExportTextPrimitive label:
                text.Draw(label);
                break;
            case ExportImagePrimitive image:
                DrawImage(image);
                break;
            case ExportDotGridPrimitive grid:
                ExportPdfDotGrid.Draw(document, canvas, grid);
                break;
            case ExportClipGroupPrimitive group:
                DrawClipGroup(group, cancellationToken);
                break;
            default:
                throw new InvalidOperationException($"Unsupported export primitive {primitive.GetType().Name}.");
        }
    }

    // Corners shrink where the rectangle is too small for the radius, as Direct2D draws them.
    private static bool AppendRoundedRect(PdfCanvas target, GeoRect rect, double radius)
    {
        target.AppendRoundedRectangle(rect.X, rect.Y, rect.Width, rect.Height, radius);
        return true;
    }

    private void DrawImage(ExportImagePrimitive image)
    {
        if (images.Get(document, image.ImageId) is not { } picture)
        {
            // Fill-mode images cover the whole shape, so their placeholder goes in the shape's icon slot like the canvas's.
            var slot = image.Fit == ExportImageFit.Meet ? image.Box : ShapeLayout.IconBox(image.Box.Width, image.Box.Height).Offset(image.Box.X, image.Box.Y);
            DrawMissingImage(slot);
            return;
        }

        // The whole image is placed so its source rectangle lands on the destination, and everything else is clipped away.
        var scaleX = image.Destination.Width / image.Source.Width;
        var scaleY = image.Destination.Height / image.Source.Height;
        canvas.SaveState();
        canvas.AppendRectangle(image.Destination.X, image.Destination.Y, image.Destination.Width, image.Destination.Height);
        canvas.Clip(PdfFillRule.NonZero);
        if (image.Clip is { } clip && ExportPdfPaths.Append(canvas, clip))
        {
            canvas.Clip(PdfFillRule.NonZero);
        }

        // Fill alpha also applies to images, and an earlier translucent fill must not fade this one.
        canvas.SetFillAlpha(1);
        canvas.DrawImage(
            picture,
            image.Destination.X - (image.Source.X * scaleX),
            image.Destination.Y - (image.Source.Y * scaleY),
            image.PixelWidth * scaleX,
            image.PixelHeight * scaleY);
        canvas.RestoreState();
    }

    // Mirrors CanvasRendererShapes.DrawMissingImage: a crossed-out box.
    private void DrawMissingImage(GeoRect box)
    {
        var cross = new GeoPathBuilder()
            .MoveTo(box.X, box.Y).LineTo(box.Right, box.Y).LineTo(box.Right, box.Bottom).LineTo(box.X, box.Bottom).Close()
            .MoveTo(box.X, box.Y).LineTo(box.Right, box.Bottom)
            .MoveTo(box.X, box.Bottom).LineTo(box.Right, box.Y)
            .Build();
        var stroke = ExportStroke.Plain(placeholderColor, ExportCanvasMetrics.MissingImageStrokeWidth);
        ExportPdfStyles.Paint(canvas, null, stroke, target => ExportPdfPaths.Append(target, cross));
    }

    // Every ancestor section narrows the clip, so the shape is cut to the intersection of all of them.
    private void DrawClipGroup(ExportClipGroupPrimitive group, CancellationToken cancellationToken)
    {
        canvas.SaveState();
        foreach (var outline in group.Clip.Outlines())
        {
            if (ExportPdfPaths.Append(canvas, outline))
            {
                canvas.Clip(PdfFillRule.NonZero);
            }
        }

        DrawAll(group.Children, cancellationToken);
        canvas.RestoreState();
    }
}
