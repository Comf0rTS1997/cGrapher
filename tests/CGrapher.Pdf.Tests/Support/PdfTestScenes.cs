namespace CGrapher.Pdf.Tests.Support;

/// <summary>Documents exercising every feature at once, for validity and determinism checks.</summary>
internal static class PdfTestScenes
{
    /// <summary>Paths, dashes, alpha, nested clips, a form stamped twice, a JPEG, pixels with alpha and Segoe UI text.</summary>
    public static PdfDocument Rich(PdfDocument document)
    {
        var page = document.AddPage(400, 300);
        var canvas = page.Canvas;
        canvas.SetFillColor(new PdfColor(200, 30, 30));
        canvas.SetFillAlpha(.5);
        canvas.AppendRoundedRectangle(10, 10, 120, 60, 8);
        canvas.Fill(PdfFillRule.NonZero);
        canvas.SetStrokeColor(new PdfColor(0, 0, 200));
        canvas.SetLineWidth(2);
        canvas.SetDash([6, 4], 0);
        canvas.MoveTo(10, 100);
        canvas.CurveTo(50, 50, 100, 150, 150, 100);
        canvas.Stroke();

        canvas.SaveState();
        canvas.AppendEllipse(200, 150, 80, 50);
        canvas.Clip(PdfFillRule.NonZero);
        canvas.SaveState();
        canvas.AppendRectangle(150, 120, 200, 200);
        canvas.Clip(PdfFillRule.EvenOdd);
        canvas.DrawImage(document.AddJpeg(PdfTestJpegs.Rgb(4, 2), true), 150, 120, 80, 40);
        canvas.RestoreState();
        canvas.RestoreState();

        var form = document.AddForm(20, 20);
        form.Canvas.SetFillColor(PdfColor.Black);
        form.Canvas.AppendEllipse(10, 10, 3, 3);
        form.Canvas.Fill(PdfFillRule.NonZero);
        canvas.DrawForm(form, 300, 20);
        canvas.DrawForm(form, 320, 20);

        var pixels = new PdfPixelImage(2, 2, new byte[] { 255, 0, 0, 0, 255, 0, 0, 0, 255, 255, 255, 255 }, new byte[] { 255, 128, 64, 0 });
        canvas.DrawImage(document.AddImage(pixels, false), 300, 200, 40, 40);

        var font = document.AddFont(PdfTestFonts.SegoeUi());
        canvas.SetFillColor(PdfColor.Black);
        canvas.SetFillAlpha(1);
        canvas.DrawText(font.CreateRun("Hello, Größe Ω"), new PdfTextStyle(14, true, PdfFontSimulation.None), 20, 250);
        canvas.DrawText(font.CreateRun("Simulated"), new PdfTextStyle(12, false, PdfFontSimulation.Bold | PdfFontSimulation.Italic), 20, 280);
        return document;
    }
}
