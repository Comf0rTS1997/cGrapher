namespace CGrapher.Core.Geometry;

/// <summary>One drawing command of a <see cref="GeoPath"/>; all coordinates are absolute.</summary>
public abstract record GeoPathCommand
{
    private protected GeoPathCommand()
    {
    }
}

/// <summary>Starts a new subpath at the point.</summary>
public sealed record GeoMoveTo(GeoPoint To) : GeoPathCommand;

/// <summary>Straight line to the point.</summary>
public sealed record GeoLineTo(GeoPoint To) : GeoPathCommand;

/// <summary>Elliptical arc to the point; IsClockwise maps to SVG sweep-flag 1 on a y-down surface.</summary>
public sealed record GeoArcTo(GeoPoint To, double RadiusX, double RadiusY, bool IsLargeArc, bool IsClockwise) : GeoPathCommand;

/// <summary>Quadratic Bezier curve to the point.</summary>
public sealed record GeoQuadTo(GeoPoint Control, GeoPoint To) : GeoPathCommand;

/// <summary>Cubic Bezier curve to the point.</summary>
public sealed record GeoCubicTo(GeoPoint Control1, GeoPoint Control2, GeoPoint To) : GeoPathCommand;

/// <summary>Closes the current subpath back to its start.</summary>
public sealed record GeoClose : GeoPathCommand;
