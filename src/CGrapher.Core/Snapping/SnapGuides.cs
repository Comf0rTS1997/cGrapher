using CGrapher.Core.Geometry;
using CGrapher.Core.Model;

namespace CGrapher.Core.Snapping;

/// <summary>Smart guides: snaps edges and centres of a moving box to the closest aligned node.</summary>
public static class SnapGuides
{
    /// <summary>On-screen distance within which an edge or centre snaps.</summary>
    public const double ThresholdPixels = 6;

    /// <summary>On-screen length a guide extends past the aligned boxes.</summary>
    public const double OverhangPixels = 12;

    /// <summary>Best horizontal and vertical alignment of the moving box against every non-excluded node.</summary>
    public static SnapGuideResult Align(GeoRect moving, IReadOnlyList<DiagramNode> nodes, IReadOnlySet<string> excludedIds, double zoom)
    {
        ArgumentNullException.ThrowIfNull(nodes);
        ArgumentNullException.ThrowIfNull(excludedIds);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(zoom);
        var threshold = ThresholdPixels / zoom;
        Match? bestX = null;
        Match? bestY = null;
        foreach (var node in nodes)
        {
            if (excludedIds.Contains(node.Id))
            {
                continue;
            }

            bestX = BestMatch(bestX, [moving.X, moving.Center.X, moving.Right], [node.X, node.Center.X, node.Bounds.Right], node, threshold);
            bestY = BestMatch(bestY, [moving.Y, moving.Center.Y, moving.Bottom], [node.Y, node.Center.Y, node.Bounds.Bottom], node, threshold);
        }

        return BuildResult(moving, bestX, bestY, OverhangPixels / zoom);
    }

    private static Match? BestMatch(Match? best, ReadOnlySpan<double> anchors, ReadOnlySpan<double> targets, DiagramNode node, double threshold)
    {
        foreach (var anchor in anchors)
        {
            foreach (var target in targets)
            {
                var diff = target - anchor;
                if (Math.Abs(diff) < threshold && (best is null || Math.Abs(diff) < Math.Abs(best.Value.Diff)))
                {
                    best = new Match(diff, target, node.Bounds);
                }
            }
        }

        return best;
    }

    private static SnapGuideResult BuildResult(GeoRect moving, Match? bestX, Match? bestY, double overhang)
    {
        var dx = bestX?.Diff ?? 0;
        var dy = bestY?.Diff ?? 0;
        var lines = new List<SnapGuideLine>();
        if (bestX is { } x)
        {
            var top = Math.Min(x.Bounds.Y, moving.Y + dy) - overhang;
            var bottom = Math.Max(x.Bounds.Bottom, moving.Y + dy + moving.Height) + overhang;
            lines.Add(new SnapGuideLine(new GeoPoint(x.At, top), new GeoPoint(x.At, bottom)));
        }

        if (bestY is { } y)
        {
            var left = Math.Min(y.Bounds.X, moving.X + dx) - overhang;
            var right = Math.Max(y.Bounds.Right, moving.X + dx + moving.Width) + overhang;
            lines.Add(new SnapGuideLine(new GeoPoint(left, y.At), new GeoPoint(right, y.At)));
        }

        return new SnapGuideResult(dx, dy, lines);
    }

    private readonly record struct Match(double Diff, double At, GeoRect Bounds);
}
