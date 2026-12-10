using System.Diagnostics;
using CGrapher.Core.Export;
using CGrapher.Pdf;

namespace CGrapher.App.Export;

/// <summary>Draws the labels of one PDF: selectable text in embedded font subsets, or DirectWrite glyph outlines for lines the PDF text cannot show.</summary>
internal sealed class ExportPdfText
{
    private const double Half = .5;

    private readonly PdfDocument document;
    private readonly PdfCanvas canvas;
    private readonly ExportTextMode mode;
    private readonly IExportGlyphOutlines glyphOutlines;
    private readonly ExportPdfFonts fonts;
    private readonly string defaultFamily;

    // Embedded fonts by program; null marks a font that may not or cannot be embedded, whose text becomes outlines.
    private readonly Dictionary<PdfTrueTypeFont, PdfFont?> embedded = [];

    /// <summary>Text whose own family cannot be embedded is written in the default family.</summary>
    public ExportPdfText(PdfDocument document, PdfCanvas canvas, ExportTextMode mode, IExportGlyphOutlines glyphOutlines, ExportPdfFonts fonts, string defaultFamily)
    {
        this.document = document;
        this.canvas = canvas;
        this.mode = mode;
        this.glyphOutlines = glyphOutlines;
        this.fonts = fonts;
        this.defaultFamily = defaultFamily;
    }

    public void Draw(ExportTextPrimitive text)
    {
        ArgumentNullException.ThrowIfNull(text);
        canvas.SaveState();
        if (text.Clip is { } clip)
        {
            canvas.AppendRectangle(clip.X, clip.Y, clip.Width, clip.Height);
            canvas.Clip(PdfFillRule.NonZero);
        }

        ExportPdfStyles.SetFill(canvas, text.Color);
        foreach (var line in text.Lines.Where(line => line.Text.Length > 0))
        {
            if (mode == ExportTextMode.Outlines || !TryDrawText(text, line))
            {
                DrawOutline(line, text.Font);
            }
        }

        canvas.RestoreState();
    }

    // Lines needing shaping or glyphs the face lacks go out as outlines, which DirectWrite shapes and fills in from fallback fonts like the canvas.
    private bool TryDrawText(ExportTextPrimitive text, ExportTextLine line)
    {
        if (ExportPdfShaping.NeedsShaping(line.Text) || fonts.Resolve(text.Font, defaultFamily) is not { } face || Embed(face.Program) is not { } font)
        {
            return false;
        }

        try
        {
            var run = font.CreateRun(line.Text);
            if (!run.IsComplete)
            {
                return false;
            }

            // Centred lines stay centred on their box although a stand-in face, such as static Segoe UI for Segoe UI Variable, has other widths.
            var x = text.Alignment == ExportTextAlignment.Center ? line.Box.X + ((line.Box.Width - run.Width(text.Font.Size)) * Half) : line.Box.X;
            canvas.DrawText(run, new PdfTextStyle(text.Font.Size, text.Font.Underline, face.Simulation), x, line.Baseline);
            return true;
        }
        catch (PdfFontFormatException exception)
        {
            Trace.TraceWarning($"PDF export: {face.Program.PostScriptName} cannot show '{line.Text}', so its text is drawn as outlines: {exception.Message}");
            embedded[face.Program] = null;
            return false;
        }
    }

    private PdfFont? Embed(PdfTrueTypeFont program)
    {
        if (embedded.TryGetValue(program, out var font))
        {
            return font;
        }

        if (!program.Embedding.AllowsEmbedding())
        {
            Trace.TraceWarning($"PDF export: {program.PostScriptName} does not allow embedding ({program.Embedding}), so its text is drawn as outlines.");
        }

        font = program.Embedding.AllowsEmbedding() ? document.AddFont(program) : null;
        embedded.Add(program, font);
        return font;
    }

    private void DrawOutline(ExportTextLine line, ExportFont font)
    {
        if (ExportPdfPaths.Append(canvas, glyphOutlines.LineOutline(line.Text, font), line.Origin))
        {
            canvas.Fill(PdfFillRule.NonZero);
        }
    }
}
