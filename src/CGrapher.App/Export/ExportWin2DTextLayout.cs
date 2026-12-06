using CGrapher.Core.Export;
using Microsoft.Graphics.Canvas;
using Microsoft.Graphics.Canvas.Text;

namespace CGrapher.App.Export;

/// <summary>Breaks and measures export labels with DirectWrite, exactly as the canvas lays them out.</summary>
public sealed class ExportWin2DTextLayout : IExportTextLayout
{
    private const float NoHeight = 0;

    // DirectWrite's character trimming sign, which the canvas draws on section titles that do not fit.
    private const string Ellipsis = "…";

    private readonly ExportWin2DFonts fonts;
    private readonly ICanvasResourceCreator device;

    public ExportWin2DTextLayout(ExportWin2DFonts fonts)
    {
        this.fonts = fonts;

        // Layouts need only the shared device's DirectWrite factory, which every thread may use.
        device = CanvasDevice.GetSharedDevice();
    }

    public ExportTextBlock Layout(ExportTextRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(request.Text);
        var wrap = request.Wrapping == ExportTextWrapping.Wrap;
        using var format = fonts.CreateFormat(request.Font, wrap ? CanvasWordWrapping.EmergencyBreak : CanvasWordWrapping.NoWrap);
        using var layout = new CanvasTextLayout(device, request.Text, format, wrap ? (float)request.MaxWidth : ExportWin2DFonts.UnboundedWidth, NoHeight);
        ExportWin2DFonts.Underline(layout, request.Text, request.Font.Underline);
        var block = Measure(layout, request.Text);
        if (request.Wrapping != ExportTextWrapping.NoWrapTrimmed || block.Width <= request.MaxWidth)
        {
            return block;
        }

        return Trim(layout, request, block);
    }

    private static ExportTextBlock Measure(CanvasTextLayout layout, string text)
    {
        var lines = new List<ExportTextLineMetrics>();
        var start = 0;
        var top = 0.0;
        foreach (var metrics in layout.LineMetrics)
        {
            var visible = metrics.CharacterCount - metrics.TrailingWhitespaceCount;
            var width = visible > 0 ? RangeWidth(layout, start, visible) : 0;
            lines.Add(new ExportTextLineMetrics(text.Substring(start, visible), width, top, metrics.Height, top + metrics.Baseline));
            start += metrics.CharacterCount;
            top += metrics.Height;
        }

        var bounds = layout.LayoutBounds;
        return new ExportTextBlock(lines, bounds.Width, bounds.Height);
    }

    private static double RangeWidth(CanvasTextLayout layout, int start, int count)
    {
        var left = double.PositiveInfinity;
        var right = double.NegativeInfinity;
        foreach (var region in layout.GetCharacterRegions(start, count))
        {
            left = Math.Min(left, region.LayoutBounds.Left);
            right = Math.Max(right, region.LayoutBounds.Right);
        }

        return right > left ? right - left : 0;
    }

    // Keeps the longest run of whole clusters that fits beside the ellipsis, as DirectWrite's character trimming does.
    private ExportTextBlock Trim(CanvasTextLayout natural, ExportTextRequest request, ExportTextBlock block)
    {
        var line = block.Lines[0];
        using var ellipsis = fonts.CreateLineLayout(device, Ellipsis, request.Font);
        var ellipsisWidth = ellipsis.LayoutBounds.Width;
        var room = request.MaxWidth - ellipsisWidth;
        var kept = 0;
        var keptWidth = 0.0;
        foreach (var cluster in natural.ClusterMetrics)
        {
            if (keptWidth + cluster.Width > room)
            {
                break;
            }

            keptWidth += cluster.Width;
            kept += cluster.CharacterCount;
        }

        var prefix = request.Text[..Math.Min(kept, line.Text.Length)].TrimEnd();
        var prefixWidth = prefix.Length > 0 ? RangeWidth(natural, 0, prefix.Length) : 0;
        var width = prefixWidth + ellipsisWidth;
        var trimmed = line with { Text = prefix + Ellipsis, Width = width };
        return new ExportTextBlock(new[] { trimmed }, width, block.Height);
    }
}
