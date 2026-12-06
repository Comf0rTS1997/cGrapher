using CGrapher.Core.Geometry;
using Microsoft.Graphics.Canvas;
using Microsoft.Graphics.Canvas.Geometry;

namespace CGrapher.App.Canvas;

/// <summary>A long dashed route cut into pieces whose dash patterns continue across the cuts, so a frame dashes only the pieces in view.</summary>
internal sealed class CanvasDashedPieces : IDisposable
{
    /// <summary>Routes at least this long in world units are cut; Direct2D otherwise dashes the whole route every frame.</summary>
    public const double MinRouteLength = 2048;

    // Pieces about this long keep the pieces drawn per frame few while skipping most of a long route.
    private const double PieceLength = 512;

    // Chords per curve when measuring its length; enough that dash phases match across cuts to a hundredth of a unit.
    private const int LengthChords = 64;
    private const int MaxSubdivisions = 16;
    private const double Half = .5;
    private const double TwoThirds = 2d / 3;

    // Weight of the inner control points in the cubic Bernstein basis.
    private const double ControlWeight = 3;

    private readonly List<(CanvasGeometry Geometry, CanvasStrokeStyle Style, GeoRect Bounds)> pieces = [];

    private CanvasDashedPieces()
    {
    }

    public IReadOnlyList<(CanvasGeometry Geometry, CanvasStrokeStyle Style, GeoRect Bounds)> Pieces => pieces;

    /// <summary>Cut pieces of a route at least <see cref="MinRouteLength"/> long, or null for a shorter route.</summary>
    public static CanvasDashedPieces? Create(CanvasDevice device, GeoPath path, double strokeWidth, CanvasStrokeStyles strokes)
    {
        var segments = Segments(path);
        if (segments.Sum(Length) < MinRouteLength)
        {
            return null;
        }

        var result = new CanvasDashedPieces();
        var start = 0d;
        var piece = new List<Segment>();
        foreach (var segment in segments.SelectMany(Split))
        {
            piece.Add(segment);
            if (piece.Sum(Length) >= PieceLength)
            {
                result.Add(device, piece, start, strokeWidth, strokes);
                start += piece.Sum(Length);
                piece.Clear();
            }
        }

        if (piece.Count > 0)
        {
            result.Add(device, piece, start, strokeWidth, strokes);
        }

        return result;
    }

    public void Dispose()
    {
        foreach (var (geometry, style, _) in pieces)
        {
            geometry.Dispose();
            style.Dispose();
        }
    }

    // Lines stay lines; quadratic corners become the equivalent cubics, so every curve splits the same way.
    private static List<Segment> Segments(GeoPath path)
    {
        var segments = new List<Segment>();
        var current = default(GeoPoint);
        foreach (var command in path.Commands)
        {
            var next = command switch
            {
                GeoMoveTo move => move.To,
                GeoLineTo line => line.To,
                GeoQuadTo quad => quad.To,
                GeoCubicTo cubic => cubic.To,
                _ => throw new InvalidOperationException($"Wire routes contain no {command.GetType().Name} commands."),
            };

            if (command is GeoLineTo)
            {
                segments.Add(new Segment(current, null, null, next));
            }
            else if (command is GeoQuadTo quad)
            {
                segments.Add(new Segment(current, current + ((quad.Control - current) * TwoThirds), next + ((quad.Control - next) * TwoThirds), next));
            }
            else if (command is GeoCubicTo cubic)
            {
                segments.Add(new Segment(current, cubic.Control1, cubic.Control2, next));
            }

            current = next;
        }

        return segments;
    }

    // De Casteljau halving keeps every piece exactly on the original curve.
    private static IEnumerable<Segment> Split(Segment segment)
    {
        var pending = new Stack<(Segment Segment, int Depth)>();
        pending.Push((segment, 0));
        while (pending.TryPop(out var item))
        {
            if (Length(item.Segment) <= PieceLength || item.Depth >= MaxSubdivisions)
            {
                yield return item.Segment;
                continue;
            }

            var (first, second) = Halve(item.Segment);
            pending.Push((second, item.Depth + 1));
            pending.Push((first, item.Depth + 1));
        }
    }

    private static (Segment First, Segment Second) Halve(Segment s)
    {
        if (s.Control1 is not { } c1 || s.Control2 is not { } c2)
        {
            var middle = s.Start.Lerp(s.End, Half);
            return (new Segment(s.Start, null, null, middle), new Segment(middle, null, null, s.End));
        }

        var (ab, bc, cd) = (s.Start.Lerp(c1, Half), c1.Lerp(c2, Half), c2.Lerp(s.End, Half));
        var (abc, bcd) = (ab.Lerp(bc, Half), bc.Lerp(cd, Half));
        var mid = abc.Lerp(bcd, Half);
        return (new Segment(s.Start, ab, abc, mid), new Segment(mid, bcd, cd, s.End));
    }

    private static double Length(Segment s)
    {
        if (s.Control1 is not { } c1 || s.Control2 is not { } c2)
        {
            return s.Start.DistanceTo(s.End);
        }

        var length = 0d;
        var previous = s.Start;
        for (var i = 1; i <= LengthChords; i++)
        {
            var point = PointAt(s.Start, c1, c2, s.End, (double)i / LengthChords);
            length += previous.DistanceTo(point);
            previous = point;
        }

        return length;
    }

    private static GeoPoint PointAt(GeoPoint p0, GeoPoint p1, GeoPoint p2, GeoPoint p3, double t)
    {
        var u = 1 - t;
        return (p0 * (u * u * u)) + (p1 * (ControlWeight * u * u * t)) + (p2 * (ControlWeight * u * t * t)) + (p3 * (t * t * t));
    }

    private void Add(CanvasDevice device, List<Segment> piece, double startLength, double strokeWidth, CanvasStrokeStyles strokes)
    {
        using var builder = new CanvasPathBuilder(device);
        builder.BeginFigure(CanvasPathGeometry.ToVector(piece[0].Start));
        var points = new List<GeoPoint> { piece[0].Start };
        foreach (var segment in piece)
        {
            if (segment.Control1 is { } c1 && segment.Control2 is { } c2)
            {
                builder.AddCubicBezier(CanvasPathGeometry.ToVector(c1), CanvasPathGeometry.ToVector(c2), CanvasPathGeometry.ToVector(segment.End));
                points.Add(c1);
                points.Add(c2);
            }
            else
            {
                builder.AddLine(CanvasPathGeometry.ToVector(segment.End));
            }

            points.Add(segment.End);
        }

        builder.EndFigure(CanvasFigureLoop.Open);
        var box = GeoRect.Union(points.Select(point => new GeoRect(point.X, point.Y, 0, 0)))!.Value.Inflate(strokeWidth);
        pieces.Add((CanvasGeometry.CreatePath(builder), strokes.RoundDashedFrom(startLength / strokeWidth), box));
    }

    private readonly record struct Segment(GeoPoint Start, GeoPoint? Control1, GeoPoint? Control2, GeoPoint End);
}
