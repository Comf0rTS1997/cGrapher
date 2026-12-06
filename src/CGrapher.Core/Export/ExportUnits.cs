namespace CGrapher.Core.Export;

/// <summary>Unit conversions between world units (DIPs, 96 per inch), PDF points and millimetres.</summary>
public static class ExportUnits
{
    /// <summary>World units per inch: one world unit is one DIP, drawn as one pixel at 100 %.</summary>
    public const double DipsPerInch = 96;

    public const double PointsPerInch = 72;

    public const double MillimetresPerInch = 25.4;

    /// <summary>PDF points per world unit when printed at actual size.</summary>
    public const double PointsPerDip = PointsPerInch / DipsPerInch;

    public static double MillimetresToPoints(double millimetres) => millimetres / MillimetresPerInch * PointsPerInch;

    public static double PointsToMillimetres(double points) => points / PointsPerInch * MillimetresPerInch;
}
