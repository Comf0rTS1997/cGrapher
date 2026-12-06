using CGrapher.Core.Geometry;
using CGrapher.Core.Model;
using CGrapher.Core.Sections;

namespace CGrapher.App.Canvas;

/// <summary>Sections a shape is clipped to, outermost first; the first Skip of them are lifted while the shape is dragged out.</summary>
internal readonly record struct CanvasSectionClip(IReadOnlyList<DiagramNode> Sections, SectionClipPath Path, int Skip)
{
    public static CanvasSectionClip None { get; } = new([], SectionClipPath.None, 0);

    /// <summary>Number of sections that still clip the shape.</summary>
    public int Count => Sections.Count - Skip;

    public DiagramNode this[int level] => Sections[Skip + level];

    /// <summary>True when drawing the bounds needs the clip layers rather than merely fitting inside them.</summary>
    public bool Clips(GeoRect bounds) => Count > 0 && (Skip > 0 || !Path.Contains(bounds));

    /// <summary>Part of the bounds inside every clipping section's box, ignoring rounded corners, or null when none of it is.</summary>
    public GeoRect? VisiblePart(GeoRect bounds)
    {
        GeoRect? visible = bounds;
        for (var level = 0; level < Count && visible is { } current; level++)
        {
            visible = current.Intersection(this[level].Bounds);
        }

        return visible;
    }
}
