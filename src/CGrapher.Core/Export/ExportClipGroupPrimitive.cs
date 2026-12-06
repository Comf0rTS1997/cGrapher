using CGrapher.Core.Geometry;
using CGrapher.Core.Sections;

namespace CGrapher.Core.Export;

/// <summary>A shape's primitives clipped to its ancestor sections: apply every clip outline (their intersection), draw the children, restore.</summary>
public sealed class ExportClipGroupPrimitive : ExportPrimitive
{
    public ExportClipGroupPrimitive(string? sourceId, SectionClipPath clip, IReadOnlyList<ExportPrimitive> children)
        : base(ExportPrimitiveRole.SectionClip, sourceId, ClippedBounds(clip, children))
    {
        Clip = clip;
        Children = children;
    }

    /// <summary>Rounded rectangles to clip to, outermost first, in export coordinates.</summary>
    public SectionClipPath Clip { get; }

    public IReadOnlyList<ExportPrimitive> Children { get; }

    internal override ExportPrimitive Offset(double dx, double dy) =>
        new ExportClipGroupPrimitive(SourceId, Clip.Offset(dx, dy), Children.Select(child => child.Offset(dx, dy)).ToArray());

    private static GeoRect ClippedBounds(SectionClipPath clip, IReadOnlyList<ExportPrimitive> children)
    {
        ArgumentNullException.ThrowIfNull(clip);
        ArgumentNullException.ThrowIfNull(children);
        if (clip.IsNone)
        {
            throw new ArgumentException("A clip group needs at least one clip rectangle.", nameof(clip));
        }

        var bounds = GeoRect.Union(children.Select(child => child.Bounds)) ?? throw new ArgumentException("A clip group needs children.", nameof(children));
        return ExportGeometry.Intersect(bounds, clip.Bounds!.Value);
    }
}
