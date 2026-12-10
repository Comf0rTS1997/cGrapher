using CGrapher.Core.Model;
using CGrapher.Core.Routing;

namespace CGrapher.Core.Interaction;

/// <summary>Text measurement from the renderer, so section title and wire label chips hit-test at their drawn size.</summary>
public interface ICanvasLabelMeasurer : IWireLabelMeasurer
{
    /// <summary>Width in screen DIPs of the section's title chip at the metrics' section chip size, padding included (the chip is clipped to the title box).</summary>
    double SectionTitleWidth(DiagramNode section, DiagramTextMetrics metrics);
}
