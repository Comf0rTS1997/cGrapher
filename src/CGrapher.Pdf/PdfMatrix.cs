namespace CGrapher.Pdf;

/// <summary>Affine transform [A B C D E F] as PDF writes it: a point (x, y) maps to (A·x + C·y + E, B·x + D·y + F).</summary>
public readonly record struct PdfMatrix(double A, double B, double C, double D, double E, double F)
{
    public static PdfMatrix Identity { get; } = new(1, 0, 0, 1, 0, 0);

    public static PdfMatrix Translation(double x, double y) => new(1, 0, 0, 1, x, y);

    public static PdfMatrix Scaling(double x, double y) => new(x, 0, 0, y, 0, 0);

    /// <summary>Maps a top-left origin with y pointing down onto PDF's bottom-left origin; applying it twice gives the identity.</summary>
    public static PdfMatrix TopLeftOrigin(double pageHeight) => new(1, 0, 0, -1, 0, pageHeight);

    /// <summary>This transform followed by the next one.</summary>
    public PdfMatrix Then(PdfMatrix next) => new(
        (A * next.A) + (B * next.C),
        (A * next.B) + (B * next.D),
        (C * next.A) + (D * next.C),
        (C * next.B) + (D * next.D),
        (E * next.A) + (F * next.C) + next.E,
        (E * next.B) + (F * next.D) + next.F);

    public (double X, double Y) Apply(double x, double y) => ((A * x) + (C * y) + E, (B * x) + (D * y) + F);
}
