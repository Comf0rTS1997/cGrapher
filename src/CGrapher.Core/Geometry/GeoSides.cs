namespace CGrapher.Core.Geometry;

/// <summary>Rectangle sides a resize moves: one side, or the two sides that meet at a corner.</summary>
[Flags]
public enum GeoSides
{
    None = 0,
    West = 1,
    North = 2,
    East = 4,
    South = 8,
}
