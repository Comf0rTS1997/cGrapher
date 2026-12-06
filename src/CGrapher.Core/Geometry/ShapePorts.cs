using CGrapher.Core.Model;

namespace CGrapher.Core.Geometry;

/// <summary>Port positions and side selection for wire attachment, in world coordinates.</summary>
public static class ShapePorts
{
    private const double ParallelogramPortInsetRatio = .5;

    /// <summary>All sides in the order ports are probed.</summary>
    public static IReadOnlyList<DiagramPortSide> Sides { get; } =
        [DiagramPortSide.North, DiagramPortSide.East, DiagramPortSide.South, DiagramPortSide.West];

    public static GeoPoint Position(DiagramNode node, DiagramPortSide side)
    {
        ArgumentNullException.ThrowIfNull(node);
        return Position(node.Kind, node.Bounds, side);
    }

    /// <summary>Port at the middle of a side; parallelogram side ports sit on the slanted edge.</summary>
    public static GeoPoint Position(DiagramNodeKind kind, GeoRect bounds, DiagramPortSide side)
    {
        var inset = kind == DiagramNodeKind.Parallelogram
            ? ShapeMetrics.ParallelogramSkew(bounds.Width) * ParallelogramPortInsetRatio
            : 0;
        return side switch
        {
            DiagramPortSide.North => new GeoPoint(bounds.X + (bounds.Width / 2), bounds.Y),
            DiagramPortSide.South => new GeoPoint(bounds.X + (bounds.Width / 2), bounds.Bottom),
            DiagramPortSide.East => new GeoPoint(bounds.Right - inset, bounds.Y + (bounds.Height / 2)),
            _ => new GeoPoint(bounds.X + inset, bounds.Y + (bounds.Height / 2)),
        };
    }

    /// <summary>Unit vector pointing out of the side.</summary>
    public static GeoPoint Direction(DiagramPortSide side) => side switch
    {
        DiagramPortSide.North => new GeoPoint(0, -1),
        DiagramPortSide.East => new GeoPoint(1, 0),
        DiagramPortSide.South => new GeoPoint(0, 1),
        _ => new GeoPoint(-1, 0),
    };

    public static bool IsHorizontal(DiagramPortSide side) => side is DiagramPortSide.East or DiagramPortSide.West;

    /// <summary>Side of the box that faces the point, comparing offsets relative to the box size.</summary>
    public static DiagramPortSide FacingSide(GeoRect bounds, GeoPoint point)
    {
        var center = bounds.Center;
        var dx = (point.X - center.X) / bounds.Width;
        var dy = (point.Y - center.Y) / bounds.Height;
        if (Math.Abs(dx) >= Math.Abs(dy))
        {
            return dx >= 0 ? DiagramPortSide.East : DiagramPortSide.West;
        }

        return dy >= 0 ? DiagramPortSide.South : DiagramPortSide.North;
    }

    /// <summary>Side a loose wire end enters from, pointing back toward the other end.</summary>
    public static DiagramPortSide FreeSide(GeoPoint from, GeoPoint point)
    {
        var dx = from.X - point.X;
        var dy = from.Y - point.Y;
        if (Math.Abs(dx) >= Math.Abs(dy))
        {
            return dx >= 0 ? DiagramPortSide.East : DiagramPortSide.West;
        }

        return dy >= 0 ? DiagramPortSide.South : DiagramPortSide.North;
    }

    /// <summary>Closest port strictly within maxDistance of the point, or null.</summary>
    public static DiagramPortSide? NearestPort(DiagramNode node, GeoPoint point, double maxDistance)
    {
        ArgumentNullException.ThrowIfNull(node);
        DiagramPortSide? best = null;
        var bestDistance = maxDistance;
        foreach (var side in Sides)
        {
            var distance = Position(node, side).DistanceTo(point);
            if (distance < bestDistance)
            {
                bestDistance = distance;
                best = side;
            }
        }

        return best;
    }
}
