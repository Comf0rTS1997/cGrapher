using CGrapher.Core.Export;
using Microsoft.Graphics.Canvas.Geometry;

namespace CGrapher.App.Export;

/// <summary>Win2D stroke styles for one drawing pass, shared between primitives with the same caps, joins and dashes.</summary>
internal sealed class ExportWin2DStrokeStyles : IDisposable
{
    private readonly Dictionary<string, CanvasStrokeStyle> styles = new(StringComparer.Ordinal);

    public CanvasStrokeStyle Get(ExportStroke stroke)
    {
        // Win2D measures dashes in stroke widths, while the scene gives them in world units.
        var dashes = stroke.Dashes.Select(length => (float)(length / stroke.Width)).ToArray();
        var key = $"{stroke.Cap}|{stroke.Join}|{string.Join(',', dashes)}";
        if (styles.TryGetValue(key, out var existing))
        {
            return existing;
        }

        var cap = stroke.Cap == ExportLineCap.Round ? CanvasCapStyle.Round : CanvasCapStyle.Flat;
        var style = new CanvasStrokeStyle
        {
            StartCap = cap,
            EndCap = cap,
            DashCap = cap,
            LineJoin = stroke.Join == ExportLineJoin.Round ? CanvasLineJoin.Round : CanvasLineJoin.Miter,
            MiterLimit = (float)ExportStroke.MiterLimit,
        };

        if (dashes.Length > 0)
        {
            style.CustomDashStyle = dashes;
        }

        styles.Add(key, style);
        return style;
    }

    public void Dispose()
    {
        foreach (var style in styles.Values)
        {
            style.Dispose();
        }

        styles.Clear();
    }
}
