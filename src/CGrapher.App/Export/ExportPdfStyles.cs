using CGrapher.Core.Export;
using CGrapher.Pdf;

namespace CGrapher.App.Export;

/// <summary>Sets export fills and strokes on a PDF canvas: colour, constant alpha and stroke style.</summary>
internal static class ExportPdfStyles
{
    public static PdfColor Color(ExportColor color) => new(color.R, color.G, color.B);

    public static void SetFill(PdfCanvas canvas, ExportColor color)
    {
        canvas.SetFillColor(Color(color));
        canvas.SetFillAlpha(color.Opacity);
    }

    /// <summary>Sets the stroke; dash lengths stay in world units, which PDF dash arrays use too.</summary>
    public static void SetStroke(PdfCanvas canvas, ExportStroke stroke)
    {
        canvas.SetStrokeColor(Color(stroke.Color));
        canvas.SetStrokeAlpha(stroke.Color.Opacity);
        canvas.SetLineWidth(stroke.Width);
        canvas.SetLineCap(stroke.Cap == ExportLineCap.Round ? PdfLineCap.Round : PdfLineCap.Butt);
        canvas.SetLineJoin(stroke.Join == ExportLineJoin.Round ? PdfLineJoin.Round : PdfLineJoin.Miter);
        canvas.SetMiterLimit(ExportStroke.MiterLimit);
        canvas.SetDash(stroke.Dashes, 0);
    }

    /// <summary>Fills (non-zero) and then strokes whatever the append action adds, as the canvas draws shapes; the action reports whether it added anything.</summary>
    public static void Paint(PdfCanvas canvas, ExportColor? fill, ExportStroke? stroke, Func<PdfCanvas, bool> append)
    {
        // One fill-and-stroke operator treats both as one object, so a translucent stroke would not blend over its fill; such shapes are painted twice.
        var together = fill is not null && stroke is not null && stroke.Color.IsOpaque;
        if (fill is { } color && !together)
        {
            SetFill(canvas, color);
            AppendAndPaint(canvas, append, target => target.Fill(PdfFillRule.NonZero));
        }

        if (stroke is null)
        {
            return;
        }

        SetStroke(canvas, stroke);
        if (!together)
        {
            AppendAndPaint(canvas, append, target => target.Stroke());
            return;
        }

        SetFill(canvas, fill!.Value);
        AppendAndPaint(canvas, append, target => target.FillAndStroke(PdfFillRule.NonZero));
    }

    private static void AppendAndPaint(PdfCanvas canvas, Func<PdfCanvas, bool> append, Action<PdfCanvas> paint)
    {
        if (append(canvas))
        {
            paint(canvas);
        }
    }
}
