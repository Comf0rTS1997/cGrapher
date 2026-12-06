using CGrapher.Core.Geometry;

namespace CGrapher.Core.Export;

/// <summary>The canvas dot grid over an area: minor dots on every grid point, then a major dot on every DotsPerMajor-th point.</summary>
public sealed class ExportDotGridPrimitive : ExportPrimitive
{
    /// <summary>Most dots a grid may need when drawn one by one; past this, raster and PDF writers take seconds and PDF files swell, so the grid is left out.</summary>
    public const long DotLimit = 1_000_000;

    /// <summary>Smallest dot diameter worth drawing, in output pixels (points for PDF); smaller dots would only tint the background.</summary>
    public const double MinDotDiameter = 1;

    public ExportDotGridPrimitive(
        GeoRect area,
        GeoPoint majorOrigin,
        double spacing,
        int dotsPerMajor,
        double minorRadius,
        ExportColor minorColor,
        double majorRadius,
        ExportColor majorColor,
        double outputScale)
        : base(ExportPrimitiveRole.DotGrid, null, area)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(spacing);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(dotsPerMajor);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(outputScale);
        Area = area;
        MajorOrigin = majorOrigin;
        Spacing = spacing;
        DotsPerMajor = dotsPerMajor;
        MinorRadius = minorRadius;
        MinorColor = minorColor;
        MajorRadius = majorRadius;
        MajorColor = majorColor;
        OutputScale = outputScale;
    }

    /// <summary>Area covered; dots are cut off at its edges.</summary>
    public GeoRect Area { get; }

    /// <summary>A grid point carrying a major dot (the world origin); every grid point is a whole number of spacings from it.</summary>
    public GeoPoint MajorOrigin { get; }

    public double Spacing { get; }

    public int DotsPerMajor { get; }

    public double MinorRadius { get; }

    public ExportColor MinorColor { get; }

    public double MajorRadius { get; }

    public ExportColor MajorColor { get; }

    /// <summary>Output pixels (points for PDF, user units for SVG) per world unit the scene is exported at.</summary>
    public double OutputScale { get; }

    /// <summary>Most dots the grid draws at its output scale over an area its size, wherever the lattice falls.</summary>
    public long WorstCaseDotCount
    {
        get
        {
            var minor = IsVisible(MinorRadius, OutputScale) ? WorstCaseCount(Spacing, MinorRadius) : 0;
            var major = IsVisible(MajorRadius, OutputScale) ? WorstCaseCount(Spacing * DotsPerMajor, MajorRadius) : 0;
            return (long)Math.Min(minor + major, long.MaxValue);
        }
    }

    /// <summary>Centre of every minor dot reaching into the area, major points included; none when they are below a pixel at the output scale.</summary>
    public ExportDotLattice MinorCenters() => MinorCenters(OutputScale);

    /// <summary>Minor dot centres for a renderer drawing at another scale, such as a preview.</summary>
    public ExportDotLattice MinorCenters(double outputScale) =>
        IsVisible(MinorRadius, outputScale) ? Centers(Spacing, MinorRadius) : ExportDotLattice.Empty;

    /// <summary>Centre of every major dot reaching into the area; draw these over the minor dots.</summary>
    public ExportDotLattice MajorCenters() => MajorCenters(OutputScale);

    /// <summary>Major dot centres for a renderer drawing at another scale, such as a preview.</summary>
    public ExportDotLattice MajorCenters(double outputScale) =>
        IsVisible(MajorRadius, outputScale) ? Centers(Spacing * DotsPerMajor, MajorRadius) : ExportDotLattice.Empty;

    internal override ExportPrimitive Offset(double dx, double dy) => new ExportDotGridPrimitive(
        Area.Offset(dx, dy),
        MajorOrigin + new GeoPoint(dx, dy),
        Spacing,
        DotsPerMajor,
        MinorRadius,
        MinorColor,
        MajorRadius,
        MajorColor,
        OutputScale);

    private static bool IsVisible(double radius, double outputScale) => 2 * radius * outputScale >= MinDotDiameter;

    private ExportDotLattice Centers(double step, double radius)
    {
        var reach = Area.Inflate(radius);
        var firstColumn = Math.Ceiling((reach.X - MajorOrigin.X) / step);
        var lastColumn = Math.Floor((reach.Right - MajorOrigin.X) / step);
        var firstRow = Math.Ceiling((reach.Y - MajorOrigin.Y) / step);
        var lastRow = Math.Floor((reach.Bottom - MajorOrigin.Y) / step);
        return new ExportDotLattice(MajorOrigin, step, firstColumn, firstRow, (long)(lastColumn - firstColumn + 1), (long)(lastRow - firstRow + 1));
    }

    // A span of length L holds at most floor(L / step) + 1 lattice points, whatever the offset.
    private double WorstCaseCount(double step, double radius) =>
        (Math.Floor((Area.Width + (2 * radius)) / step) + 1) * (Math.Floor((Area.Height + (2 * radius)) / step) + 1);
}
