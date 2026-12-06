using System.Buffers.Binary;

namespace CGrapher.Pdf;

/// <summary>Images, forms and text.</summary>
public sealed partial class PdfCanvas
{
    /// <summary>Horizontal shift per unit of height of simulated italics, about 12 degrees like typical obliques.</summary>
    internal const double ItalicSkew = 0.2126;

    /// <summary>Outline stroke width of simulated bold, as a fraction of the font size.</summary>
    internal const double BoldStrokePerEm = 0.03;

    private const int TextRenderFillStroke = 2;
    private const int GlyphBytes = 2;

    /// <summary>Draws the image upright into the rectangle with its first pixel row at the top.</summary>
    public void DrawImage(PdfImage image, double x, double y, double width, double height)
    {
        ArgumentNullException.ThrowIfNull(image);
        image.EnsureOwner(document);
        SaveState();

        // An image fills the unit square bottom-up, so in this y-down space it is flipped back while it is scaled.
        Transform(new PdfMatrix(width, 0, 0, -height, x, y + height));
        content.Name(Resources.Image(image.Reference)).Space();
        Operator(PdfOperators.PaintXObject);
        RestoreState();
    }

    /// <summary>Draws the form with its origin at the point.</summary>
    public void DrawForm(PdfForm form, double x, double y)
    {
        ArgumentNullException.ThrowIfNull(form);
        form.EnsureOwner(document);
        if (ReferenceEquals(form.Canvas, this))
        {
            throw new InvalidOperationException("A form cannot draw itself.");
        }

        SaveState();
        Transform(PdfMatrix.Translation(x, y));
        content.Name(Resources.Form(form.Reference)).Space();
        Operator(PdfOperators.PaintXObject);
        RestoreState();
    }

    /// <summary>Draws a complete glyph run from the baseline origin in the current fill colour and alpha; the run's font records the glyphs for its subset.</summary>
    public void DrawText(PdfGlyphRun run, PdfTextStyle style, double x, double baseline)
    {
        ArgumentNullException.ThrowIfNull(run);
        ArgumentNullException.ThrowIfNull(style);
        EnsureNoPath(nameof(DrawText));
        run.Font.EnsureOwner(document);
        if (!run.IsComplete)
        {
            throw new InvalidOperationException($"The font {run.Font.Program.PostScriptName} has no glyphs for {run.DescribeMissing()}; draw this text another way.");
        }

        var bold = style.Simulation.HasFlag(PdfFontSimulation.Bold);
        if (bold && (state.FillColor is null || state.FillAlpha is null))
        {
            throw new InvalidOperationException("Set the fill colour and alpha before drawing text with simulated bold in a form.");
        }

        if (style.Underline && run.Font.Program.UnderlineThickness <= 0)
        {
            throw new PdfFontFormatException($"The font {run.Font.Program.PostScriptName} gives no underline thickness.");
        }

        var fontName = Resources.Font(run.Font.Use(run));
        if (bold)
        {
            SaveState();
            Embolden(state.FillColor!.Value, state.FillAlpha!.Value, style.Size);
        }

        ShowGlyphs(run, style, fontName, x, baseline, bold);
        if (bold)
        {
            RestoreState();
        }

        if (style.Underline)
        {
            Underline(run, style.Size, x, baseline);
        }
    }

    // Simulated bold outlines every glyph in its own fill colour, which thickens the strokes evenly.
    private void Embolden(PdfColor color, double alpha, double size)
    {
        SetStrokeColor(color);
        SetStrokeAlpha(alpha);
        SetLineWidth(size * BoldStrokePerEm);
        SetLineJoin(PdfLineJoin.Round);
    }

    private void ShowGlyphs(PdfGlyphRun run, PdfTextStyle style, string fontName, double x, double baseline, bool bold)
    {
        Operator(PdfOperators.BeginText);
        content.Name(fontName).Space();
        Operand(style.Size, CoordinateDecimals);
        Operator(PdfOperators.TextFont);
        if (bold)
        {
            content.Integer(TextRenderFillStroke).Space();
            Operator(PdfOperators.TextRenderMode);
        }

        // The text matrix flips y back so glyphs stand upright in this y-down space; simulated italics lean them right.
        var skew = style.Simulation.HasFlag(PdfFontSimulation.Italic) ? ItalicSkew : 0;
        Matrix(new PdfMatrix(1, 0, skew, -1, x, baseline));
        Operator(PdfOperators.TextMatrix);
        var glyphs = new byte[run.Glyphs.Count * GlyphBytes];
        for (var i = 0; i < run.Glyphs.Count; i++)
        {
            BinaryPrimitives.WriteUInt16BigEndian(glyphs.AsSpan(i * GlyphBytes), run.Glyphs[i]);
        }

        content.HexString(glyphs).Space();
        Operator(PdfOperators.ShowText);
        Operator(PdfOperators.EndText);
    }

    // The font's underline position is the top of the line, measured up from the baseline.
    private void Underline(PdfGlyphRun run, double size, double x, double baseline)
    {
        var program = run.Font.Program;
        var unit = size / program.UnitsPerEm;
        AppendRectangle(x, baseline - (program.UnderlinePosition * unit), run.Width(size), program.UnderlineThickness * unit);
        Fill(PdfFillRule.NonZero);
    }
}
