namespace CGrapher.Pdf;

/// <summary>Styles a font file lacks, imitated while drawing: bold by outlining the glyphs, italic by slanting them.</summary>
[Flags]
public enum PdfFontSimulation
{
    None = 0,
    Bold = 1,
    Italic = 2,
}

/// <summary>How a glyph run is drawn: size in user space units, an underline from the font's metrics, and simulated styles.</summary>
public sealed record PdfTextStyle
{
    public PdfTextStyle(double size, bool underline, PdfFontSimulation simulation)
    {
        if (!double.IsFinite(size) || size <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(size), size, "The font size must be a positive finite number.");
        }

        Size = size;
        Underline = underline;
        Simulation = simulation;
    }

    public double Size { get; }

    public bool Underline { get; }

    public PdfFontSimulation Simulation { get; }
}
