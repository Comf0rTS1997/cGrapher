namespace CGrapher.Core.Geometry;

/// <summary>Fluent builder for immutable <see cref="GeoPath"/> instances.</summary>
public sealed class GeoPathBuilder
{
    private readonly List<GeoPathCommand> commands = [];

    public GeoPathBuilder MoveTo(GeoPoint point)
    {
        commands.Add(new GeoMoveTo(point));
        return this;
    }

    public GeoPathBuilder MoveTo(double x, double y) => MoveTo(new GeoPoint(x, y));

    public GeoPathBuilder LineTo(GeoPoint point)
    {
        commands.Add(new GeoLineTo(point));
        return this;
    }

    public GeoPathBuilder LineTo(double x, double y) => LineTo(new GeoPoint(x, y));

    public GeoPathBuilder ArcTo(double x, double y, double radiusX, double radiusY, bool isLargeArc, bool isClockwise)
    {
        commands.Add(new GeoArcTo(new GeoPoint(x, y), radiusX, radiusY, isLargeArc, isClockwise));
        return this;
    }

    public GeoPathBuilder QuadTo(GeoPoint control, GeoPoint point)
    {
        commands.Add(new GeoQuadTo(control, point));
        return this;
    }

    public GeoPathBuilder CubicTo(GeoPoint control1, GeoPoint control2, GeoPoint point)
    {
        commands.Add(new GeoCubicTo(control1, control2, point));
        return this;
    }

    public GeoPathBuilder Close()
    {
        commands.Add(new GeoClose());
        return this;
    }

    public GeoPath Build() => new(commands.ToArray());
}
