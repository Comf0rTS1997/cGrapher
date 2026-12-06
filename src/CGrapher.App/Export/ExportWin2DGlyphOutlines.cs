using System.Numerics;
using CGrapher.Core.Export;
using CGrapher.Core.Geometry;
using Microsoft.Graphics.Canvas;
using Microsoft.Graphics.Canvas.Geometry;

namespace CGrapher.App.Export;

/// <summary>Glyph outlines from DirectWrite, for vector exports that draw text as shapes.</summary>
public sealed class ExportWin2DGlyphOutlines : IExportGlyphOutlines
{
    private readonly ExportWin2DFonts fonts;
    private readonly ICanvasResourceCreator device;

    public ExportWin2DGlyphOutlines(ExportWin2DFonts fonts)
    {
        this.fonts = fonts;

        // Text geometry needs only the shared device's factories, which every thread may use.
        device = CanvasDevice.GetSharedDevice();
    }

    public GeoPath LineOutline(string text, ExportFont font)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(font);
        if (text.Length == 0)
        {
            return new GeoPathBuilder().Build();
        }

        using var layout = fonts.CreateLineLayout(device, text, font);

        // CreateText includes the underline, and the layout's top-left is its origin, so the outline moves up by the baseline.
        using var geometry = CanvasGeometry.CreateText(layout);
        var receiver = new ExportWin2DPathReceiver(new Vector2(0, -layout.LineMetrics[0].Baseline));
        geometry.SendPathTo(receiver);
        return receiver.Build();
    }
}
