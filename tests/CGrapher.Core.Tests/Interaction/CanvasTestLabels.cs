using CGrapher.Core.Interaction;
using CGrapher.Core.Model;

namespace CGrapher.Core.Tests.Interaction;

/// <summary>Monospaced stand-in for the renderer's text measurement.</summary>
internal sealed class CanvasTestLabels : ICanvasLabelMeasurer
{
    public const double CharWidth = 7;
    public const double ChipPadding = 16;

    public double SectionTitleWidth(DiagramNode section, DiagramTextMetrics metrics) => (section.Label.Length * CharWidth) + ChipPadding;

    public double WireLabelWidth(DiagramWire wire, DiagramTextMetrics metrics) => (wire.Label.Length * CharWidth) + ChipPadding;
}
