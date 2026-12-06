using CGrapher.Core.Geometry;

namespace CGrapher.Core.Routing;

/// <summary>Everything needed to draw and hit-test one wire, in world coordinates.</summary>
public sealed class WireGeometry
{
    /// <summary>Width of the label box centred on the wire midpoint.</summary>
    public const double LabelWidth = 220;

    /// <summary>Height of the label box centred on the wire midpoint.</summary>
    public const double LabelHeight = 28;

    internal WireGeometry(WireTerminals terminals, GeoPath path, IReadOnlyList<WireArrowHead> arrowHeads, GeoPoint labelAnchor, IReadOnlyList<GeoPoint> polyline, double polylineDeviation)
    {
        Terminals = terminals;
        Path = path;
        ArrowHeads = arrowHeads;
        LabelAnchor = labelAnchor;
        Polyline = polyline;
        PolylineDeviation = polylineDeviation;
    }

    /// <summary>Unshortened end points; arrow tips sit exactly here.</summary>
    public WireTerminals Terminals { get; }

    /// <summary>Stroke path, already shortened under arrowheads.</summary>
    public GeoPath Path { get; }

    /// <summary>End arrow first, then start arrow, matching the design's draw order.</summary>
    public IReadOnlyList<WireArrowHead> ArrowHeads { get; }

    /// <summary>Midpoint of the route where the label is centred.</summary>
    public GeoPoint LabelAnchor { get; }

    public GeoRect LabelBounds => LabelBox(LabelWidth);

    /// <summary>Flattened stroke path used for hit testing.</summary>
    public IReadOnlyList<GeoPoint> Polyline { get; }

    /// <summary>Most the drawn path strays from <see cref="Polyline"/>; bounds built from the polyline grow by this much to cover the curve.</summary>
    public double PolylineDeviation { get; }

    public double DistanceTo(GeoPoint point) => GeoMath.DistanceToPolyline(point, Polyline);

    /// <summary>Label box of the given width centred on the label anchor, <see cref="LabelHeight"/> tall.</summary>
    public GeoRect LabelBox(double width) => new(LabelAnchor.X - (width / 2), LabelAnchor.Y - (LabelHeight / 2), width, LabelHeight);
}
