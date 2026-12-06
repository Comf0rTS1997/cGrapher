using System.Numerics;
using CGrapher.Core.Camera;
using Microsoft.Graphics.Canvas;
using Microsoft.Graphics.Canvas.Brushes;
using Microsoft.UI;
using Windows.Foundation;
using Windows.UI;

namespace CGrapher.App.Canvas;

/// <summary>Adaptive dot grid drawn with one wrapping tile of minor dots and a major dot, re-rendered only when the spacing changes.</summary>
internal sealed class CanvasDotGrid
{
    // The design's soft radial dots: minor 1 px fading to 1.5 px, major 1.25 px fading to 1.75 px.
    private const float MinorDotRadius = 1.25f;
    private const float MajorDotRadius = 1.5f;
    private const int DotsPerMajor = 5;

    // CameraMath.DotSpacing stays below this many DIPs.
    private const float MaxSpacing = 64;
    private const float TileSize = MaxSpacing * DotsPerMajor;
    private const float HalfStep = 0.5f;

    private CanvasDevice? device;
    private CanvasRenderTarget? tile;
    private CanvasImageBrush? brush;
    private float tileDpi;
    private float spacing;
    private Color minorColor;
    private Color majorColor;

    /// <summary>Fills the viewport with dots aligned to the world origin.</summary>
    public void Draw(CanvasDrawingSession session, CameraState camera, CanvasColors colors, float dpi)
    {
        var step = (float)CameraMath.DotSpacing(camera.Zoom);
        var (target, tileBrush) = EnsureTile(session.Device, dpi);
        if (step != spacing || colors.GridDot != minorColor || colors.GridMajorDot != majorColor)
        {
            RenderTile(target, step, colors);
        }

        // Tile dots sit half a step in, so shift back to put a major dot on the world origin.
        var origin = camera.Offset;
        tileBrush.SourceRectangle = new Rect(0, 0, step * DotsPerMajor, step * DotsPerMajor);
        tileBrush.Transform = Matrix3x2.CreateTranslation((float)origin.X - (step * HalfStep), (float)origin.Y - (step * HalfStep));
        session.FillRectangle(new Rect(0, 0, camera.ViewportWidth, camera.ViewportHeight), tileBrush);
    }

    /// <summary>Drops the tile; the next draw recreates it on the session device.</summary>
    public void Release()
    {
        brush?.Dispose();
        tile?.Dispose();
        brush = null;
        tile = null;
        device = null;
    }

    private (CanvasRenderTarget Tile, CanvasImageBrush Brush) EnsureTile(CanvasDevice sessionDevice, float dpi)
    {
        if (brush is not null && tile is not null && sessionDevice == device && dpi == tileDpi)
        {
            return (tile, brush);
        }

        Release();
        device = sessionDevice;
        tileDpi = dpi;
        spacing = 0;
        var newTile = new CanvasRenderTarget(sessionDevice, TileSize, TileSize, dpi);
        var newBrush = new CanvasImageBrush(sessionDevice, newTile)
        {
            ExtendX = CanvasEdgeBehavior.Wrap,
            ExtendY = CanvasEdgeBehavior.Wrap,
        };

        tile = newTile;
        brush = newBrush;
        return (newTile, newBrush);
    }

    private void RenderTile(CanvasRenderTarget target, float step, CanvasColors colors)
    {
        spacing = step;
        minorColor = colors.GridDot;
        majorColor = colors.GridMajorDot;
        using var session = target.CreateDrawingSession();
        session.Clear(Colors.Transparent);
        for (var row = 0; row < DotsPerMajor; row++)
        {
            for (var column = 0; column < DotsPerMajor; column++)
            {
                session.FillCircle(new Vector2((column + HalfStep) * step, (row + HalfStep) * step), MinorDotRadius, minorColor);
            }
        }

        session.FillCircle(new Vector2(HalfStep * step, HalfStep * step), MajorDotRadius, majorColor);
    }
}
