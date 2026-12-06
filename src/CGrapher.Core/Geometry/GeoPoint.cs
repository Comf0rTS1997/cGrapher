namespace CGrapher.Core.Geometry;

/// <summary>Immutable 2D point or vector in world or screen units.</summary>
public readonly record struct GeoPoint(double X, double Y)
{
    /// <summary>Euclidean length when the point is used as a vector.</summary>
    public double Length => double.Hypot(X, Y);

    public static GeoPoint operator +(GeoPoint a, GeoPoint b) => new(a.X + b.X, a.Y + b.Y);

    public static GeoPoint operator -(GeoPoint a, GeoPoint b) => new(a.X - b.X, a.Y - b.Y);

    public static GeoPoint operator -(GeoPoint a) => new(-a.X, -a.Y);

    public static GeoPoint operator *(GeoPoint a, double factor) => new(a.X * factor, a.Y * factor);

    public static GeoPoint operator /(GeoPoint a, double divisor) => new(a.X / divisor, a.Y / divisor);

    public double DistanceTo(GeoPoint other) => double.Hypot(other.X - X, other.Y - Y);

    /// <summary>Linear interpolation toward the target, t = 0 gives this point.</summary>
    public GeoPoint Lerp(GeoPoint target, double t) => new(X + ((target.X - X) * t), Y + ((target.Y - Y) * t));

    /// <summary>Unit vector in the same direction; the zero vector stays zero.</summary>
    public GeoPoint Normalized()
    {
        var length = Length;
        return length == 0 ? this : this / length;
    }
}
