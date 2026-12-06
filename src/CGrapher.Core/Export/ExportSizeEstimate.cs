namespace CGrapher.Core.Export;

/// <summary>Output size for the dialog's live estimate: pixels for raster and SVG, points for PDF pages.</summary>
public sealed record ExportSizeEstimate(double Width, double Height, ExportSizeUnit Unit, bool IsTooLarge, bool IsClipped)
{
    /// <summary>Problems the export works around without blocking; the dialog shows them as warnings.</summary>
    public IReadOnlyList<ExportProblem> Warnings { get; init; } = [];

    /// <summary>True when the dot grid was asked for but would pass <see cref="ExportDotGridPrimitive.DotLimit"/> and is left out.</summary>
    public bool OmitsDots => Warnings.Any(warning => warning.Kind == ExportProblemKind.DotGridOmitted);
}
