using System.Text;
using CGrapher.Core.Geometry;

namespace CGrapher.Core.Export;

internal sealed partial class ExportSvgSession
{
    private const string NoPaint = "none";
    private const string RoundValue = "round";
    private const string ButtCap = "butt";
    private const string MiterJoin = "miter";

    private static string Number(double value) => ExportNumberFormat.Format(value);

    private static string Reference(string id) => $"url(#{id})";

    private void Attribute(string name, double value) => writer.WriteAttributeString(name, Number(value));

    private void RectAttributes(GeoRect rect)
    {
        Attribute("x", rect.X);
        Attribute("y", rect.Y);
        Attribute("width", rect.Width);
        Attribute("height", rect.Height);
    }

    private void ClipAttribute(string? clipId)
    {
        if (clipId is not null)
        {
            writer.WriteAttributeString("clip-path", Reference(clipId));
        }
    }

    private void FillAttributes(ExportColor? fill)
    {
        if (fill is not { } color)
        {
            writer.WriteAttributeString("fill", NoPaint);
            return;
        }

        writer.WriteAttributeString("fill", color.ToHex());
        if (!color.IsOpaque)
        {
            Attribute("fill-opacity", color.Opacity);
        }
    }

    private void StrokeAttributes(ExportStroke? stroke)
    {
        if (stroke is null)
        {
            return;
        }

        writer.WriteAttributeString("stroke", stroke.Color.ToHex());
        if (!stroke.Color.IsOpaque)
        {
            Attribute("stroke-opacity", stroke.Color.Opacity);
        }

        Attribute("stroke-width", stroke.Width);
        writer.WriteAttributeString("stroke-linecap", stroke.Cap == ExportLineCap.Round ? RoundValue : ButtCap);
        writer.WriteAttributeString("stroke-linejoin", stroke.Join == ExportLineJoin.Round ? RoundValue : MiterJoin);
        if (stroke.Join == ExportLineJoin.Miter)
        {
            Attribute("stroke-miterlimit", ExportStroke.MiterLimit);
        }

        if (stroke.IsDashed)
        {
            writer.WriteAttributeString("stroke-dasharray", string.Join(' ', stroke.Dashes.Select(Number)));
        }
    }

    // Absolute commands and invariant, trimmed numbers keep the file small and the same in every culture.
    private static string PathData(GeoPath path)
    {
        var text = new StringBuilder();
        foreach (var command in path.Commands)
        {
            AppendCommand(text, command);
        }

        return text.ToString();
    }

    private static void AppendCommand(StringBuilder text, GeoPathCommand command)
    {
        switch (command)
        {
            case GeoMoveTo move:
                text.Append('M').Append(Point(move.To));
                break;
            case GeoLineTo line:
                text.Append('L').Append(Point(line.To));
                break;
            case GeoArcTo arc:
                text.Append('A').Append(Number(arc.RadiusX)).Append(' ').Append(Number(arc.RadiusY))
                    .Append(" 0 ").Append(arc.IsLargeArc ? '1' : '0').Append(' ').Append(arc.IsClockwise ? '1' : '0')
                    .Append(' ').Append(Point(arc.To));
                break;
            case GeoQuadTo quad:
                text.Append('Q').Append(Point(quad.Control)).Append(' ').Append(Point(quad.To));
                break;
            case GeoCubicTo cubic:
                text.Append('C').Append(Point(cubic.Control1)).Append(' ').Append(Point(cubic.Control2)).Append(' ').Append(Point(cubic.To));
                break;
            case GeoClose:
                text.Append('Z');
                break;
            default:
                throw new InvalidOperationException($"Unsupported path command {command.GetType().Name}.");
        }
    }

    private static string Point(GeoPoint point) => Number(point.X) + " " + Number(point.Y);
}
