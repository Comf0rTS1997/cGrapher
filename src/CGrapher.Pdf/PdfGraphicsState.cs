namespace CGrapher.Pdf;

/// <summary>Graphics state parameters the canvas last set, so it can skip operators that would change nothing; null means not known.</summary>
internal sealed record PdfGraphicsState
{
    /// <summary>PDF's miter limit when a page starts.</summary>
    public const double DefaultMiterLimit = 10;

    /// <summary>A page starts with PDF's default state.</summary>
    public static PdfGraphicsState PageDefaults { get; } = new()
    {
        LineWidth = 1,
        LineCap = PdfLineCap.Butt,
        LineJoin = PdfLineJoin.Miter,
        MiterLimit = DefaultMiterLimit,
        Dash = new PdfDash([], 0),
        FillColor = PdfColor.Black,
        StrokeColor = PdfColor.Black,
        FillAlpha = 1,
        StrokeAlpha = 1,
    };

    /// <summary>A form inherits the state of whatever draws it, so nothing is known when it starts.</summary>
    public static PdfGraphicsState Unknown { get; } = new();

    public double? LineWidth { get; init; }

    public PdfLineCap? LineCap { get; init; }

    public PdfLineJoin? LineJoin { get; init; }

    public double? MiterLimit { get; init; }

    public PdfDash? Dash { get; init; }

    public PdfColor? FillColor { get; init; }

    public PdfColor? StrokeColor { get; init; }

    public double? FillAlpha { get; init; }

    public double? StrokeAlpha { get; init; }
}

/// <summary>Dash lengths and phase; equal when the lengths match one by one.</summary>
internal sealed record PdfDash(IReadOnlyList<double> Lengths, double Phase)
{
    public bool Equals(PdfDash? other) => other is not null && Phase == other.Phase && Lengths.SequenceEqual(other.Lengths);

    public override int GetHashCode() => HashCode.Combine(Phase, Lengths.Count);
}
