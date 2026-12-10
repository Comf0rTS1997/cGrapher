using CGrapher.Core.Export;
using CGrapher.Pdf;

namespace CGrapher.App.Export;

/// <summary>Writes an export scene as a one-page PDF with cGrapher's own writer: text as embedded subsets of the installed fonts or glyph outlines.</summary>
public sealed class ExportPdfWriter
{
    private const string Creator = "cGrapher";

    private readonly IExportGlyphOutlines glyphOutlines;
    private readonly ExportPdfFonts fonts;
    private readonly ExportPdfImages images;
    private readonly TimeProvider clock;

    public ExportPdfWriter(IExportGlyphOutlines glyphOutlines, ExportPdfFonts fonts, ExportPdfImages images, TimeProvider clock)
    {
        this.glyphOutlines = glyphOutlines;
        this.fonts = fonts;
        this.images = images;
        this.clock = clock;
    }

    /// <summary>Lays the scene out on its page and writes the document to the stream, which stays open; text whose family cannot be embedded takes the default family; cancelling stops between primitives.</summary>
    public async Task WriteAsync(ExportScene scene, ExportPdfOptions options, string title, string defaultFamily, Stream output, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(scene);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(title);
        ArgumentException.ThrowIfNullOrWhiteSpace(defaultFamily);
        ArgumentNullException.ThrowIfNull(output);
        var layout = ExportSizing.Pdf(options, scene.Width, scene.Height);
        var pictures = await images.LoadAsync(scene, cancellationToken).ConfigureAwait(false);
        var document = new PdfDocument(new PdfDocumentInfo(title, Creator, Creator, clock.GetLocalNow()));
        var canvas = document.AddPage(layout.PageWidth, layout.PageHeight).Canvas;

        // The page canvas already uses points from the top-left corner, so placing the scene is a scale and a translate.
        canvas.Transform(PdfMatrix.Scaling(layout.Scale, layout.Scale).Then(PdfMatrix.Translation(layout.ContentRect.X, layout.ContentRect.Y)));
        var text = new ExportPdfText(document, canvas, options.TextMode, glyphOutlines, fonts, defaultFamily);
        new ExportPdfRenderer(document, canvas, text, pictures).Draw(scene, cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();
        document.Save(output);
    }
}
