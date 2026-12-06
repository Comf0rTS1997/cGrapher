using System.Numerics;
using CGrapher.Core.Geometry;
using Microsoft.Graphics.Canvas.Geometry;

namespace CGrapher.App.Export;

/// <summary>Collects a Win2D geometry's figures into a Core path, moved by a fixed offset.</summary>
internal sealed partial class ExportWin2DPathReceiver : ICanvasPathReceiver
{
    private readonly GeoPathBuilder builder = new();
    private readonly Vector2 offset;

    public ExportWin2DPathReceiver(Vector2 offset)
    {
        this.offset = offset;
    }

    public GeoPath Build() => builder.Build();

    public void BeginFigure(Vector2 startPoint, CanvasFigureFill figureFill)
    {
        builder.MoveTo(ToPoint(startPoint));
    }

    public void AddArc(Vector2 endPoint, float radiusX, float radiusY, float rotationAngle, CanvasSweepDirection sweepDirection, CanvasArcSize arcSize)
    {
        // Core arcs are never rotated; DirectWrite outlines contain no arcs at all, so this only guards future callers.
        if (rotationAngle != 0)
        {
            throw new NotSupportedException("Rotated arcs cannot be exported.");
        }

        var end = ToPoint(endPoint);
        builder.ArcTo(end.X, end.Y, radiusX, radiusY, arcSize == CanvasArcSize.Large, sweepDirection == CanvasSweepDirection.Clockwise);
    }

    public void AddCubicBezier(Vector2 controlPoint1, Vector2 controlPoint2, Vector2 endPoint)
    {
        builder.CubicTo(ToPoint(controlPoint1), ToPoint(controlPoint2), ToPoint(endPoint));
    }

    public void AddLine(Vector2 endPoint)
    {
        builder.LineTo(ToPoint(endPoint));
    }

    public void AddQuadraticBezier(Vector2 controlPoint, Vector2 endPoint)
    {
        builder.QuadTo(ToPoint(controlPoint), ToPoint(endPoint));
    }

    // Glyph outlines are wound for the non-zero rule, which every exported path uses.
    public void SetFilledRegionDetermination(CanvasFilledRegionDetermination filledRegionDetermination)
    {
    }

    public void SetSegmentOptions(CanvasFigureSegmentOptions figureSegmentOptions)
    {
    }

    public void EndFigure(CanvasFigureLoop figureLoop)
    {
        if (figureLoop == CanvasFigureLoop.Closed)
        {
            builder.Close();
        }
    }

    private GeoPoint ToPoint(Vector2 point) => new(point.X + offset.X, point.Y + offset.Y);
}
