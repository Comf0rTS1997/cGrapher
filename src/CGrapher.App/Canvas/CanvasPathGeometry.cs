using System.Numerics;
using CGrapher.Core.Geometry;
using Microsoft.Graphics.Canvas;
using Microsoft.Graphics.Canvas.Geometry;
using Windows.Foundation;

namespace CGrapher.App.Canvas;

/// <summary>Converts Core geometry into Win2D geometry and primitives.</summary>
internal static class CanvasPathGeometry
{
    public static CanvasGeometry Create(ICanvasResourceCreator creator, GeoPath path)
    {
        using var builder = new CanvasPathBuilder(creator);
        var figure = new Figure(false, Vector2.Zero);
        foreach (var command in path.Commands)
        {
            figure = Append(builder, command, figure);
        }

        if (figure.IsOpen)
        {
            builder.EndFigure(CanvasFigureLoop.Open);
        }

        return CanvasGeometry.CreatePath(builder);
    }

    public static Vector2 ToVector(GeoPoint point) => new((float)point.X, (float)point.Y);

    public static Rect ToRect(GeoRect rect) => new(rect.X, rect.Y, rect.Width, rect.Height);

    public static GeoRect ToGeoRect(Rect rect) => new(rect.X, rect.Y, rect.Width, rect.Height);

    /// <summary>True when any part of the segment lies inside the rectangle (Liang-Barsky clipping).</summary>
    public static bool SegmentIntersects(GeoPoint start, GeoPoint end, GeoRect rect)
    {
        var (dx, dy) = (end.X - start.X, end.Y - start.Y);
        var (enter, exit) = (0d, 1d);
        return Clip(-dx, start.X - rect.X, ref enter, ref exit)
            && Clip(dx, rect.Right - start.X, ref enter, ref exit)
            && Clip(-dy, start.Y - rect.Y, ref enter, ref exit)
            && Clip(dy, rect.Bottom - start.Y, ref enter, ref exit);
    }

    /// <summary>Smallest rectangle enclosing both, without the allocation of GeoRect.Union.</summary>
    public static GeoRect Union(GeoRect a, GeoRect b)
    {
        var left = Math.Min(a.X, b.X);
        var top = Math.Min(a.Y, b.Y);
        return new GeoRect(left, top, Math.Max(a.Right, b.Right) - left, Math.Max(a.Bottom, b.Bottom) - top);
    }

    // Narrows the segment's [enter, exit] range to one side of a rectangle edge; false once nothing is left.
    private static bool Clip(double denominator, double numerator, ref double enter, ref double exit)
    {
        if (denominator == 0)
        {
            return numerator >= 0;
        }

        var t = numerator / denominator;
        if (denominator < 0)
        {
            enter = Math.Max(enter, t);
        }
        else
        {
            exit = Math.Min(exit, t);
        }

        return enter <= exit;
    }

    private static Figure Append(CanvasPathBuilder builder, GeoPathCommand command, Figure figure)
    {
        if (command is GeoMoveTo move)
        {
            if (figure.IsOpen)
            {
                builder.EndFigure(CanvasFigureLoop.Open);
            }

            var start = ToVector(move.To);
            builder.BeginFigure(start);
            return new Figure(true, start);
        }

        if (command is GeoClose)
        {
            if (figure.IsOpen)
            {
                builder.EndFigure(CanvasFigureLoop.Closed);
            }

            return figure with { IsOpen = false };
        }

        // Like SVG, drawing after a close starts a new figure at the closed figure's start.
        if (!figure.IsOpen)
        {
            builder.BeginFigure(figure.Start);
        }

        AddSegment(builder, command);
        return figure with { IsOpen = true };
    }

    private static void AddSegment(CanvasPathBuilder builder, GeoPathCommand command)
    {
        switch (command)
        {
            case GeoLineTo line:
                builder.AddLine(ToVector(line.To));
                break;
            case GeoArcTo arc:
                builder.AddArc(
                    ToVector(arc.To),
                    (float)arc.RadiusX,
                    (float)arc.RadiusY,
                    0,
                    arc.IsClockwise ? CanvasSweepDirection.Clockwise : CanvasSweepDirection.CounterClockwise,
                    arc.IsLargeArc ? CanvasArcSize.Large : CanvasArcSize.Small);
                break;
            case GeoQuadTo quad:
                builder.AddQuadraticBezier(ToVector(quad.Control), ToVector(quad.To));
                break;
            case GeoCubicTo cubic:
                builder.AddCubicBezier(ToVector(cubic.Control1), ToVector(cubic.Control2), ToVector(cubic.To));
                break;
            default:
                throw new InvalidOperationException($"Unsupported path command {command.GetType().Name}.");
        }
    }

    private readonly record struct Figure(bool IsOpen, Vector2 Start);
}
