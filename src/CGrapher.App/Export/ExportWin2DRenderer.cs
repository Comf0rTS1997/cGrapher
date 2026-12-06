using CGrapher.App.Canvas;
using CGrapher.Core.Export;
using CGrapher.Core.Geometry;
using Microsoft.Graphics.Canvas;
using Microsoft.Graphics.Canvas.Geometry;
using Microsoft.Graphics.Canvas.Text;
using Windows.Foundation;
using Windows.UI;

namespace CGrapher.App.Export;

/// <summary>Draws an export scene with Win2D, for raster files and the export dialog's preview.</summary>
public sealed class ExportWin2DRenderer
{
    private const float OpaqueLayer = 1;

    private readonly ExportWin2DFonts fonts;

    public ExportWin2DRenderer(ExportWin2DFonts fonts)
    {
        this.fonts = fonts;
    }

    /// <summary>Draws every primitive in order; the session transform must map world units to output DIPs at the output scale (pixels per world unit), and the scene's images must be loaded.</summary>
    public void Draw(CanvasDrawingSession session, ExportScene scene, ExportWin2DBitmaps bitmaps, double outputScale)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(scene);
        ArgumentNullException.ThrowIfNull(bitmaps);

        // Grayscale text, because ClearType needs an opaque target and exports may be transparent.
        session.Antialiasing = CanvasAntialiasing.Antialiased;
        session.TextAntialiasing = CanvasTextAntialiasing.Grayscale;
        using var strokes = new ExportWin2DStrokeStyles();
        var pass = new DrawingPass(session, bitmaps, strokes, ToColor(ExportSceneColors.For(scene.Theme).TextSecondary), outputScale);
        foreach (var primitive in scene.Primitives)
        {
            DrawPrimitive(pass, primitive);
        }
    }

    private static Color ToColor(ExportColor color) => Color.FromArgb(color.A, color.R, color.G, color.B);

    private static Rect ToRect(GeoRect rect) => CanvasPathGeometry.ToRect(rect);

    private static void DrawRect(DrawingPass pass, ExportRectPrimitive rect)
    {
        var bounds = ToRect(rect.Rect);
        var radius = (float)rect.CornerRadius;
        if (rect.Fill is { } fill)
        {
            pass.Session.FillRoundedRectangle(bounds, radius, radius, ToColor(fill));
        }

        if (rect.Stroke is { } stroke)
        {
            pass.Session.DrawRoundedRectangle(bounds, radius, radius, ToColor(stroke.Color), (float)stroke.Width, pass.Strokes.Get(stroke));
        }
    }

    private static void DrawPath(DrawingPass pass, ExportPathPrimitive path)
    {
        using var geometry = CanvasPathGeometry.Create(pass.Session, path.Path);
        if (path.Fill is { } fill)
        {
            pass.Session.FillGeometry(geometry, ToColor(fill));
        }

        if (path.Stroke is { } stroke)
        {
            pass.Session.DrawGeometry(geometry, ToColor(stroke.Color), (float)stroke.Width, pass.Strokes.Get(stroke));
        }
    }

    private static void DrawImage(DrawingPass pass, ExportImagePrimitive image)
    {
        if (pass.Bitmaps.Get(image.ImageId) is not { } bitmap)
        {
            // Fill-mode images cover the whole shape, so their placeholder goes in the shape's icon slot like the canvas's.
            var slot = image.Fit == ExportImageFit.Meet ? image.Box : ShapeLayout.IconBox(image.Box.Width, image.Box.Height).Offset(image.Box.X, image.Box.Y);
            DrawMissingImage(pass, slot);
            return;
        }

        using var clip = image.Clip is { } outline ? CanvasPathGeometry.Create(pass.Session, outline) : null;
        using var layer = clip is null ? null : pass.Session.CreateLayer(OpaqueLayer, clip);

        // The scene's source rectangle is in file pixels, the decoded bitmap may be shrunk or turned upright.
        var size = bitmap.Size;
        var scaleX = size.Width / image.PixelWidth;
        var scaleY = size.Height / image.PixelHeight;
        var source = new Rect(image.Source.X * scaleX, image.Source.Y * scaleY, image.Source.Width * scaleX, image.Source.Height * scaleY);
        pass.Session.DrawImage(bitmap, ToRect(image.Destination), source, OpaqueLayer, CanvasImageInterpolation.HighQualityCubic);
    }

    // Mirrors CanvasRendererShapes.DrawMissingImage: a crossed-out box.
    private static void DrawMissingImage(DrawingPass pass, GeoRect box)
    {
        var width = (float)ExportCanvasMetrics.MissingImageStrokeWidth;
        var (left, top, right, bottom) = ((float)box.X, (float)box.Y, (float)box.Right, (float)box.Bottom);
        pass.Session.DrawRectangle(ToRect(box), pass.PlaceholderColor, width);
        pass.Session.DrawLine(left, top, right, bottom, pass.PlaceholderColor, width);
        pass.Session.DrawLine(left, bottom, right, top, pass.PlaceholderColor, width);
    }

    private static void DrawDots(DrawingPass pass, ExportDotGridPrimitive grid)
    {
        using var layer = pass.Session.CreateLayer(OpaqueLayer, ToRect(grid.Area));
        var minor = ToColor(grid.MinorColor);
        foreach (var center in grid.MinorCenters(pass.OutputScale))
        {
            pass.Session.FillCircle((float)center.X, (float)center.Y, (float)grid.MinorRadius, minor);
        }

        var major = ToColor(grid.MajorColor);
        foreach (var center in grid.MajorCenters(pass.OutputScale))
        {
            pass.Session.FillCircle((float)center.X, (float)center.Y, (float)grid.MajorRadius, major);
        }
    }

    private void DrawPrimitive(DrawingPass pass, ExportPrimitive primitive)
    {
        switch (primitive)
        {
            case ExportRectPrimitive rect:
                DrawRect(pass, rect);
                break;
            case ExportPathPrimitive path:
                DrawPath(pass, path);
                break;
            case ExportTextPrimitive text:
                DrawText(pass, text);
                break;
            case ExportImagePrimitive image:
                DrawImage(pass, image);
                break;
            case ExportDotGridPrimitive grid:
                DrawDots(pass, grid);
                break;
            case ExportClipGroupPrimitive group:
                DrawClipGroup(pass, group);
                break;
            default:
                throw new InvalidOperationException($"Unsupported export primitive {primitive.GetType().Name}.");
        }
    }

    private void DrawText(DrawingPass pass, ExportTextPrimitive text)
    {
        using var layer = text.Clip is { } clip ? pass.Session.CreateLayer(OpaqueLayer, ToRect(clip)) : null;
        var color = ToColor(text.Color);
        foreach (var line in text.Lines)
        {
            if (line.Text.Length == 0)
            {
                continue;
            }

            using var layout = fonts.CreateLineLayout(pass.Session, line.Text, text.Font);
            var top = line.Baseline - layout.LineMetrics[0].Baseline;
            pass.Session.DrawTextLayout(layout, (float)line.Box.X, (float)top, color);
        }
    }

    // One nested layer per ancestor section, so the shape is clipped to the intersection of all of them.
    private void DrawClipGroup(DrawingPass pass, ExportClipGroupPrimitive group)
    {
        var geometries = new List<CanvasGeometry>();
        var layers = new Stack<CanvasActiveLayer>();
        try
        {
            foreach (var outline in group.Clip.Outlines())
            {
                var geometry = CanvasPathGeometry.Create(pass.Session, outline);
                geometries.Add(geometry);
                layers.Push(pass.Session.CreateLayer(OpaqueLayer, geometry));
            }

            foreach (var child in group.Children)
            {
                DrawPrimitive(pass, child);
            }
        }
        finally
        {
            while (layers.Count > 0)
            {
                layers.Pop().Dispose();
            }

            geometries.ForEach(geometry => geometry.Dispose());
        }
    }

    private readonly record struct DrawingPass(CanvasDrawingSession Session, ExportWin2DBitmaps Bitmaps, ExportWin2DStrokeStyles Strokes, Color PlaceholderColor, double OutputScale);
}
