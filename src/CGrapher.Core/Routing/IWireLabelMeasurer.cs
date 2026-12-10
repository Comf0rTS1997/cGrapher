using CGrapher.Core.Model;

namespace CGrapher.Core.Routing;

/// <summary>Measures the label chip the canvas draws for a wire, so area queries file each chip at its drawn width.</summary>
public interface IWireLabelMeasurer
{
    /// <summary>Width in world units of the wire's label chip, padding included, in the font and chip the metrics resolve for it; only asked for non-empty labels.</summary>
    double WireLabelWidth(DiagramWire wire, DiagramTextMetrics metrics);
}
