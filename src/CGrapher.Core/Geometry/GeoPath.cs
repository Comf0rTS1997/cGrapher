using System.Globalization;
using System.Text;

namespace CGrapher.Core.Geometry;

/// <summary>Immutable vector path made of absolute drawing commands.</summary>
public sealed class GeoPath
{
    internal GeoPath(IReadOnlyList<GeoPathCommand> commands)
    {
        Commands = commands;
    }

    public IReadOnlyList<GeoPathCommand> Commands { get; }

    /// <summary>SVG path data, handy for diagnostics, tests and SVG export.</summary>
    public string ToSvgData()
    {
        var text = new StringBuilder();
        foreach (var command in Commands)
        {
            AppendSvg(text, command);
        }

        return text.ToString();
    }

    /// <summary>Approximates every subpath by a polyline, splitting each curve into the given number of segments.</summary>
    public IReadOnlyList<IReadOnlyList<GeoPoint>> Flatten(int curveSegments) => GeoPathFlattener.Flatten(Commands, curveSegments);

    /// <summary>Upper bound of how far the path strays from <see cref="Flatten"/> with the same segment count; zero for straight lines.</summary>
    public double FlatteningDeviation(int curveSegments) => GeoPathFlattener.Deviation(Commands, curveSegments);

    private static void AppendSvg(StringBuilder text, GeoPathCommand command)
    {
        switch (command)
        {
            case GeoMoveTo move:
                text.Append('M').Append(Format(move.To));
                break;
            case GeoLineTo line:
                text.Append('L').Append(Format(line.To));
                break;
            case GeoArcTo arc:
                text.Append('A').Append(Format(arc.RadiusX)).Append(' ').Append(Format(arc.RadiusY))
                    .Append(" 0 ").Append(arc.IsLargeArc ? '1' : '0').Append(' ').Append(arc.IsClockwise ? '1' : '0')
                    .Append(' ').Append(Format(arc.To));
                break;
            case GeoQuadTo quad:
                text.Append('Q').Append(Format(quad.Control)).Append(' ').Append(Format(quad.To));
                break;
            case GeoCubicTo cubic:
                text.Append('C').Append(Format(cubic.Control1)).Append(' ').Append(Format(cubic.Control2))
                    .Append(' ').Append(Format(cubic.To));
                break;
            case GeoClose:
                text.Append('Z');
                break;
            default:
                throw new InvalidOperationException($"Unsupported path command {command.GetType().Name}.");
        }
    }

    private static string Format(GeoPoint point) => Format(point.X) + " " + Format(point.Y);

    private static string Format(double value)
    {
        // Negative zero would otherwise print as "-0".
        var normalized = value == 0 ? 0 : value;
        return normalized.ToString("R", CultureInfo.InvariantCulture);
    }
}
