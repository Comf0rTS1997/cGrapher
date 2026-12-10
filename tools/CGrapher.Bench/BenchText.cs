using CGrapher.Core.Export;
using CGrapher.Core.Interaction;
using CGrapher.Core.Model;

namespace CGrapher.Bench;

/// <summary>Monospaced stand-in for the renderer's text measurement and layout; the real ones live in the app.</summary>
internal sealed class BenchText : ICanvasLabelMeasurer, IExportTextLayout
{
    private const double CharWidthRatio = .55;
    private const double LineHeightRatio = 1.3;
    private const char LineBreak = '\n';

    public double SectionTitleWidth(DiagramNode section, DiagramTextMetrics metrics) => ChipWidth(section.Label, metrics.SectionChip);

    public double WireLabelWidth(DiagramWire wire, DiagramTextMetrics metrics) => ChipWidth(wire.Label, metrics.WireChip(wire.TextStyle));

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

    private static double ChipWidth(string text, DiagramTextChip chip) => Width(text, chip.FontSize) + (2 * chip.PaddingX);
}
