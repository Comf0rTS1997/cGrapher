using CGrapher.Core.Model;

namespace CGrapher.Core.Routing;

/// <summary>Measurer for code without a renderer: every label chip gets the fixed <see cref="WireGeometry.LabelWidth"/>.</summary>
public sealed class WireLabelFixedMeasurer : IWireLabelMeasurer
{
    public double WireLabelWidth(DiagramWire wire, DiagramTextMetrics metrics) => WireGeometry.LabelWidth;
}
