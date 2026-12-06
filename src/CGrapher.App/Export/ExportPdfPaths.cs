using CGrapher.Core.Geometry;
using CGrapher.Pdf;

namespace CGrapher.App.Export;

/// <summary>Appends Core paths to a PDF canvas, arcs and quadratics as cubic Beziers; closed figures are closed, open ones stay open for strokes while fills close them.</summary>
internal static class ExportPdfPaths
{
    /// <summary>Appends the path; false when it has no segments, so there is nothing to paint or clip.</summary>
    public static bool Append(PdfCanvas canvas, GeoPath path) => Append(canvas, path, default);

    /// <summary>Appends the path moved by the offset; false when it has no segments.</summary>
    public static bool Append(PdfCanvas canvas, GeoPath path, GeoPoint offset)
    {
        ArgumentNullException.ThrowIfNull(canvas);
        ArgumentNullException.ThrowIfNull(path);
        var appended = false;
        var figureOpen = false;
        var start = default(GeoPoint);
        var current = default(GeoPoint);
        foreach (var command in path.Commands)
        {
            switch (command)
            {
                case GeoMoveTo move:
                    start = current = move.To;
                    figureOpen = false;
                    continue;
                case GeoClose:
                    if (figureOpen)
                    {
                        canvas.ClosePath();
                    }

                    // Drawing on after a close starts a new figure at the closed one's start, as in SVG.
                    figureOpen = false;
                    current = start;
                    continue;
            }

            if (!figureOpen)
            {
                MoveTo(canvas, current + offset);
                figureOpen = appended = true;
            }

            current = AppendSegment(canvas, command, current, offset);
        }

        return appended;
    }

    private static GeoPoint AppendSegment(PdfCanvas canvas, GeoPathCommand command, GeoPoint current, GeoPoint offset)
    {
        switch (command)
        {
            case GeoLineTo line:
                var end = line.To + offset;
                canvas.LineTo(end.X, end.Y);
                return line.To;
            case GeoQuadTo quad:
                CurveTo(canvas, ExportBezierCurves.FromQuadratic(current, quad.Control, quad.To), offset);
                return quad.To;
            case GeoCubicTo cubic:
                CurveTo(canvas, new ExportCubicSegment(cubic.Control1, cubic.Control2, cubic.To), offset);
                return cubic.To;
            case GeoArcTo arc:
                foreach (var curve in ExportBezierCurves.FromArc(current, arc))
                {
                    CurveTo(canvas, curve, offset);
                }

                return arc.To;
            default:
                throw new InvalidOperationException($"Unsupported path command {command.GetType().Name}.");
        }
    }

    private static void MoveTo(PdfCanvas canvas, GeoPoint point) => canvas.MoveTo(point.X, point.Y);

    private static void CurveTo(PdfCanvas canvas, ExportCubicSegment curve, GeoPoint offset)
    {
        var (first, second, end) = (curve.Control1 + offset, curve.Control2 + offset, curve.End + offset);
        canvas.CurveTo(first.X, first.Y, second.X, second.Y, end.X, end.Y);
    }
}
