namespace CGrapher.Core.Geometry;

/// <summary>Shape proportions and sizes from the approved design.</summary>
public static class ShapeMetrics
{
    /// <summary>Smallest width or height of a non-section node.</summary>
    public const double MinNodeSize = 24;

    /// <summary>Outline stroke width in world units.</summary>
    public const double StrokeWidth = 1.5;

    public const double RoundedCornerRadius = 14;

    private const double ParallelogramMaxSkew = 26;
    private const double ParallelogramSkewRatio = .22;
    private const double HexagonInsetRatio = .22;
    private const double CylinderMaxCap = 12;
    private const double CylinderCapRatio = .14;

    /// <summary>Horizontal slant of a parallelogram.</summary>
    public static double ParallelogramSkew(double width) => Math.Min(ParallelogramMaxSkew, width * ParallelogramSkewRatio);

    /// <summary>Horizontal inset of the hexagon's top and bottom edges.</summary>
    public static double HexagonInset(double width, double height) => Math.Min(width * HexagonInsetRatio, height / 2);

    /// <summary>Vertical radius of a cylinder's elliptical caps.</summary>
    public static double CylinderCap(double height) => Math.Min(CylinderMaxCap, height * CylinderCapRatio);
}
