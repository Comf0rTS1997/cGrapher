using CGrapher.Core.Export;
using CGrapher.Core.Interaction;
using CGrapher.Core.Model;

namespace CGrapher.Bench;

/// <summary>Monospaced stand-in for the renderer's text measurement and layout; the real ones live in the app.</summary>
internal sealed class BenchText : ICanvasLabelMeasurer, IExportTextLayout
{
    private const double CharWidthRatio = .55;
    private const double LineHeightRatio = 1.3;
    private const double ChipFontSize = 12;
    private const double ChipPadding = 16;
    private const char LineBreak = '\n';

    public double SectionTitleWidth(DiagramNode section) => Width(section.Label, ChipFontSize) + ChipPadding;

    public double WireLabelWidth(DiagramWire wire) => Width(wire.Label, ChipFontSize) + ChipPadding;

    public ExportTextBlock Layout(ExportTextRequest request)
    {
        var lineHeight = request.Font.Size * LineHeightRatio;
        var lines = request.Text
            .Split(LineBreak)
            .Select((text, i) => new ExportTextLineMetrics(text, Width(text, request.Font.Size), i * lineHeight, lineHeight, (i * lineHeight) + request.Font.Size))
            .ToArray();
        return new ExportTextBlock(lines, lines.Max(line => line.Width), lines.Length * lineHeight);
    }

    private static double Width(string text, double fontSize) => text.Length * fontSize * CharWidthRatio;
}
