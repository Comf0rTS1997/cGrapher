using CGrapher.Core.Geometry;
using CGrapher.Core.Model;

namespace CGrapher.Core.Sections;

/// <summary>Region a node nested in sections is drawn in: the intersection of its ancestor sections' rounded rectangles.</summary>
public sealed class SectionClipPath
{
    /// <summary>Corner radius of every clip rectangle, the radius the canvas draws sections with.</summary>
    public const double CornerRadius = SectionMetrics.CornerRadius;

    private const double Half = .5;

    private SectionClipPath(GeoRect[] rects)
    {
        Rects = Array.AsReadOnly(rects);
    }

    /// <summary>Clip of a top-level node: nothing is clipped.</summary>
    public static SectionClipPath None { get; } = new([]);

    /// <summary>Ancestor section bounds, outermost first; empty when nothing clips the node.</summary>
    public IReadOnlyList<GeoRect> Rects { get; }

    public bool IsNone => Rects.Count == 0;

    /// <summary>Intersection of the rectangles (zero-sized when they do not overlap), or null when nothing clips.</summary>
    public GeoRect? Bounds
    {
        get
        {
            if (IsNone)
            {
                return null;
            }

            var bounds = Rects[0];
            for (var i = 1; i < Rects.Count; i++)
            {
                bounds = Intersect(bounds, Rects[i]);
            }

            return bounds;
        }
    }

    /// <summary>Clip of the node from its ancestor sections; top-level nodes get <see cref="None"/> without walking anything.</summary>
    public static SectionClipPath Of(DiagramDocument document, DiagramNode node)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(node);
        if (node.ParentId is null)
        {
            return None;
        }

        var rects = new List<GeoRect>();
        var parentId = node.ParentId;
        for (var depth = 0; parentId is not null && depth < SectionHierarchy.MaxDepth; depth++)
        {
            if (document.FindNode(parentId) is not { } parent)
            {
                break;
            }

            if (parent.IsSection)
            {
                rects.Add(parent.Bounds);
            }

            parentId = parent.ParentId;
        }

        rects.Reverse();
        return rects.Count == 0 ? None : new SectionClipPath([.. rects]);
    }

    /// <summary>Rounded rectangle outline of one clip rectangle, clockwise from the end of the top-left corner.</summary>
    public static GeoPath Outline(GeoRect rect)
    {
        var r = Radius(rect);
        return new GeoPathBuilder()
            .MoveTo(rect.X + r, rect.Y)
            .LineTo(rect.Right - r, rect.Y)
            .ArcTo(rect.Right, rect.Y + r, r, r, false, true)
            .LineTo(rect.Right, rect.Bottom - r)
            .ArcTo(rect.Right - r, rect.Bottom, r, r, false, true)
            .LineTo(rect.X + r, rect.Bottom)
            .ArcTo(rect.X, rect.Bottom - r, r, r, false, true)
            .LineTo(rect.X, rect.Y + r)
            .ArcTo(rect.X + r, rect.Y, r, r, false, true)
            .Close()
            .Build();
    }

    /// <summary>Outlines of every clip rectangle, outermost first; apply them all to clip to their intersection.</summary>
    public IReadOnlyList<GeoPath> Outlines() => Rects.Select(Outline).ToArray();

    /// <summary>True when the point lies inside every rounded rectangle, edges included; always true for <see cref="None"/>.</summary>
    public bool Contains(GeoPoint point)
    {
        foreach (var rect in Rects)
        {
            if (!RoundedContains(rect, point))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>True when the whole rectangle lies inside the clip, so clipping it changes nothing.</summary>
    public bool Contains(GeoRect rect) =>
        Contains(rect.TopLeft) && Contains(new GeoPoint(rect.Right, rect.Y)) && Contains(new GeoPoint(rect.Right, rect.Bottom)) && Contains(new GeoPoint(rect.X, rect.Bottom));

    /// <summary>The same clip moved by an offset, for drawing in another coordinate space.</summary>
    public SectionClipPath Offset(double dx, double dy) => IsNone ? None : new SectionClipPath(Rects.Select(rect => rect.Offset(dx, dy)).ToArray());

    // Corners of a rectangle too small for the full radius meet in the middle, as Direct2D draws them.
    private static double Radius(GeoRect rect) => Math.Min(CornerRadius, Math.Min(rect.Width * Half, rect.Height * Half));

    private static bool RoundedContains(GeoRect rect, GeoPoint point)
    {
        if (!rect.Contains(point))
        {
            return false;
        }

        var r = Radius(rect);
        var cornerX = ClampToCore(point.X, rect.X + r, rect.Right - r);
        var cornerY = ClampToCore(point.Y, rect.Y + r, rect.Bottom - r);
        return point.DistanceTo(new GeoPoint(cornerX, cornerY)) <= r;
    }

    // When the corners meet in the middle, rounding can leave the low end a hair above the high end; the core is then their midpoint.
    private static double ClampToCore(double value, double low, double high) =>
        low <= high ? Math.Clamp(value, low, high) : (low + high) * Half;

    private static GeoRect Intersect(GeoRect a, GeoRect b)
    {
        var left = Math.Max(a.X, b.X);
        var top = Math.Max(a.Y, b.Y);
        return new GeoRect(left, top, Math.Max(0, Math.Min(a.Right, b.Right) - left), Math.Max(0, Math.Min(a.Bottom, b.Bottom) - top));
    }
}
