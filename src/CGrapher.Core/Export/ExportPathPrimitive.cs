using CGrapher.Core.Geometry;

namespace CGrapher.Core.Export;

/// <summary>Vector path, filled (non-zero) and then stroked.</summary>
public sealed class ExportPathPrimitive : ExportPrimitive
{
    public ExportPathPrimitive(ExportPrimitiveRole role, string? sourceId, GeoPath path, ExportColor? fill, ExportStroke? stroke)
        : base(role, sourceId, ExportGeometry.PaintBounds(path, stroke))
    {
        if (fill is null && stroke is null)
        {
            throw new ArgumentException("A path needs a fill, a stroke or both.", nameof(fill));
        }

        Path = path;
        Fill = fill;
        Stroke = stroke;
    }

    public GeoPath Path { get; }

    public ExportColor? Fill { get; }

    public ExportStroke? Stroke { get; }

    internal override ExportPrimitive Offset(double dx, double dy) =>
        new ExportPathPrimitive(Role, SourceId, ExportGeometry.Translate(Path, dx, dy), Fill, Stroke);
}
