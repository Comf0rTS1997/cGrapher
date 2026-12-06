using CGrapher.Core.Geometry;

namespace CGrapher.Core.Routing;

/// <summary>Notched arrowhead polygon: tip, left barb, notch, right barb.</summary>
public readonly record struct WireArrowHead(GeoPoint Tip, GeoPoint Left, GeoPoint Notch, GeoPoint Right)
{
    private const double BaseLength = 9;
    private const double LengthPerWidth = 2;
    private const double BaseHalfWidth = 4.5;
    private const double NotchRatio = .78;

    /// <summary>Polygon points in drawing order.</summary>
    public IReadOnlyList<GeoPoint> Points => [Tip, Left, Notch, Right];

    /// <summary>Arrowhead length along the wire for a stroke width.</summary>
    public static double Length(double strokeWidth) => BaseLength + (strokeWidth * LengthPerWidth);

    /// <summary>Arrowhead whose tip sits at the point and which points along the unit direction.</summary>
    public static WireArrowHead Create(GeoPoint tip, GeoPoint direction, double strokeWidth)
    {
        var length = Length(strokeWidth);
        var halfWidth = BaseHalfWidth + strokeWidth;
        var normal = new GeoPoint(-direction.Y, direction.X);
        var basePoint = tip - (direction * length);
        var notch = tip - (direction * length * NotchRatio);
        return new WireArrowHead(tip, basePoint + (normal * halfWidth), notch, basePoint - (normal * halfWidth));
    }
}
