namespace CGrapher.Core.Geometry;

/// <summary>Immutable axis-aligned rectangle with a top-left origin.</summary>
public readonly record struct GeoRect(double X, double Y, double Width, double Height)
{
    public double Right => X + Width;

    public double Bottom => Y + Height;

    public GeoPoint TopLeft => new(X, Y);

    public GeoPoint Center => new(X + (Width / 2), Y + (Height / 2));

    public double Area => Width * Height;

    /// <summary>Normalised rectangle spanning two arbitrary corner points.</summary>
    public static GeoRect FromCorners(GeoPoint a, GeoPoint b) =>
        new(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y), Math.Abs(b.X - a.X), Math.Abs(b.Y - a.Y));

    /// <summary>Smallest rectangle enclosing all inputs, or null when there are none.</summary>
    public static GeoRect? Union(IEnumerable<GeoRect> rects)
    {
        var any = false;
        double left = double.PositiveInfinity, top = double.PositiveInfinity;
        double right = double.NegativeInfinity, bottom = double.NegativeInfinity;
        foreach (var rect in rects)
        {
            any = true;
            left = Math.Min(left, rect.X);
            top = Math.Min(top, rect.Y);
            right = Math.Max(right, rect.Right);
            bottom = Math.Max(bottom, rect.Bottom);
        }

        return any ? new GeoRect(left, top, right - left, bottom - top) : null;
    }

    /// <summary>True when the point lies inside or on the edge.</summary>
    public bool Contains(GeoPoint point) =>
        point.X >= X && point.X <= Right && point.Y >= Y && point.Y <= Bottom;

    /// <summary>True when the other rectangle lies fully inside, edges included.</summary>
    public bool Contains(GeoRect other) =>
        other.X >= X && other.Y >= Y && other.Right <= Right && other.Bottom <= Bottom;

    /// <summary>True when the interiors overlap; touching edges do not count.</summary>
    public bool Intersects(GeoRect other) =>
        X < other.Right && Right > other.X && Y < other.Bottom && Bottom > other.Y;

    /// <summary>Overlap of the two rectangles, or null when their interiors do not overlap.</summary>
    public GeoRect? Intersection(GeoRect other)
    {
        var left = Math.Max(X, other.X);
        var top = Math.Max(Y, other.Y);
        var right = Math.Min(Right, other.Right);
        var bottom = Math.Min(Bottom, other.Bottom);
        return right > left && bottom > top ? new GeoRect(left, top, right - left, bottom - top) : null;
    }

    public GeoRect Inflate(double amount) => new(X - amount, Y - amount, Width + (2 * amount), Height + (2 * amount));

    public GeoRect Offset(double dx, double dy) => new(X + dx, Y + dy, Width, Height);
}
