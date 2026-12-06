using System.Globalization;

namespace CGrapher.Core.Export;

/// <summary>Deterministic number text for vector files: invariant culture, at most three decimals, no trailing zeros, no negative zero.</summary>
public static class ExportNumberFormat
{
    /// <summary>Decimals kept: a thousandth of a world unit is far below a printed dot.</summary>
    public const int Decimals = 3;

    private const string Pattern = "0.###";
    private const string Zero = "0";

    public static string Format(double value)
    {
        if (!double.IsFinite(value))
        {
            throw new ArgumentOutOfRangeException(nameof(value), value, "Vector files cannot hold NaN or infinite numbers.");
        }

        var rounded = Math.Round(value, Decimals, MidpointRounding.AwayFromZero);
        return rounded == 0 ? Zero : rounded.ToString(Pattern, CultureInfo.InvariantCulture);
    }
}
