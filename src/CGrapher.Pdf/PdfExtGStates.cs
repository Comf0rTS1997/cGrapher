namespace CGrapher.Pdf;

/// <summary>Graphics state dictionaries for constant alpha, one per distinct value and kind, shared by every page and form.</summary>
internal sealed class PdfExtGStates(PdfObjectTable objects)
{
    /// <summary>Decimals alpha keeps; finer steps are invisible in 8-bit output.</summary>
    public const int AlphaDecimals = 4;

    private readonly Dictionary<(bool Stroke, double Alpha), PdfReference> cache = [];

    public static double Normalize(double alpha)
    {
        if (!double.IsFinite(alpha) || alpha < 0 || alpha > 1)
        {
            throw new ArgumentOutOfRangeException(nameof(alpha), alpha, "Alpha must be between 0 and 1.");
        }

        return Math.Round(alpha, AlphaDecimals, MidpointRounding.AwayFromZero);
    }

    /// <summary>The shared dictionary setting the fill (ca) or stroke (CA) alpha to the value.</summary>
    public PdfReference Alpha(bool stroke, double alpha)
    {
        var key = (stroke, Normalize(alpha));
        if (cache.TryGetValue(key, out var reference))
        {
            return reference;
        }

        var dictionary = new PdfDictionary()
            .AddName(PdfNames.Type, PdfNames.ExtGState)
            .AddReal(stroke ? PdfNames.StrokeAlpha : PdfNames.FillAlpha, key.Item2, AlphaDecimals);
        reference = objects.Add(dictionary);
        cache.Add(key, reference);
        return reference;
    }
}
