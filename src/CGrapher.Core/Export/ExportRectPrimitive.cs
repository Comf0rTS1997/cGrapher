using CGrapher.Core.Geometry;

namespace CGrapher.Core.Export;

/// <summary>Rectangle with optional rounded corners, filled and then stroked.</summary>
public sealed class ExportRectPrimitive : ExportPrimitive
{
    private const double Half = .5;

    public ExportRectPrimitive(ExportPrimitiveRole role, string? sourceId, GeoRect rect, double cornerRadius, ExportColor? fill, ExportStroke? stroke)
        : base(role, sourceId, stroke is null ? rect : rect.Inflate(stroke.Width * Half))
    {
        if (fill is null && stroke is null)
        {
            throw new ArgumentException("A rectangle needs a fill, a stroke or both.", nameof(fill));
        }

        ArgumentOutOfRangeException.ThrowIfNegative(cornerRadius);
        Rect = rect;
        CornerRadius = cornerRadius;
        Fill = fill;
        Stroke = stroke;
    }

    public GeoRect Rect { get; }

    /// <summary>Radius of every corner; 0 for square corners.</summary>
    public double CornerRadius { get; }

    public ExportColor? Fill { get; }

    public ExportStroke? Stroke { get; }

    internal override ExportPrimitive Offset(double dx, double dy) => new ExportRectPrimitive(Role, SourceId, Rect.Offset(dx, dy), CornerRadius, Fill, Stroke);
}
