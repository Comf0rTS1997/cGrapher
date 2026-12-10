namespace CGrapher.Core.Geometry;

/// <summary>Rectangle corner, used for resize handles.</summary>
public enum GeoCorner
{
    NorthWest,
    NorthEast,
    SouthEast,
    SouthWest,
}

/// <summary>Helpers for <see cref="GeoCorner"/>.</summary>
public static class GeoCorners
{
    /// <summary>The two sides that meet at the corner.</summary>
    public static GeoSides Sides(this GeoCorner corner) => corner switch
    {
        GeoCorner.NorthWest => GeoSides.North | GeoSides.West,
        GeoCorner.NorthEast => GeoSides.North | GeoSides.East,
        GeoCorner.SouthEast => GeoSides.South | GeoSides.East,
        GeoCorner.SouthWest => GeoSides.South | GeoSides.West,
        _ => throw new ArgumentOutOfRangeException(nameof(corner), corner, "Unknown corner."),
    };
}
