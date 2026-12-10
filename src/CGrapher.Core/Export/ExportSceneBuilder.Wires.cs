using CGrapher.Core.Geometry;
using CGrapher.Core.Model;
using CGrapher.Core.Routing;
using Metrics = CGrapher.Core.Export.ExportCanvasMetrics;

namespace CGrapher.Core.Export;

public sealed partial class ExportSceneBuilder
{
    // Mirrors CanvasRendererWires.DrawWire without the selection and hover halos.
    private void AddWires(List<ExportPrimitive> output, ExportSceneContext context, IReadOnlyList<DiagramWire> wires)
    {
        foreach (var wire in wires)
        {
            var geometry = WireRouter.Build(context.Document, wire);
            var color = ExportColor.FromRgb(context.Swatch(wire.Color).Stroke);
            output.Add(new ExportPathPrimitive(ExportPrimitiveRole.Wire, wire.Id, geometry.Path, null, WireStroke(wire, color)));
            var arrowOutline = ExportStroke.Rounded(color, Metrics.ArrowOutlineWidth);
            foreach (var head in geometry.ArrowHeads)
            {
                output.Add(new ExportPathPrimitive(ExportPrimitiveRole.WireArrowHead, wire.Id, ExportGeometry.Polygon(head.Points), color, arrowOutline));
            }

            if (wire.Label.Length > 0)
            {
                AddWireLabel(output, context, wire, geometry.LabelAnchor);
            }
        }
    }

    private static ExportStroke WireStroke(DiagramWire wire, ExportColor color) => wire.Dashed
        ? ExportStroke.RoundedDashed(color, wire.Width, [wire.Width * Metrics.WireDashWidths, wire.Width * Metrics.WireGapWidths])
        : ExportStroke.Rounded(color, wire.Width);

    // Mirrors CanvasRendererWires.DrawWireLabel: a chip centred on the route midpoint that masks the wire.
    private void AddWireLabel(List<ExportPrimitive> output, ExportSceneContext context, DiagramWire wire, GeoPoint anchor)
    {
        var chipMetrics = context.TextMetrics.WireChip(wire.TextStyle);
        var font = LabelFont(context.TextMetrics.FamilyOf(wire.TextStyle), chipMetrics.FontSize, wire.TextStyle);
        var block = LayoutText(new ExportTextRequest(wire.Label, font, double.PositiveInfinity, ExportTextWrapping.NoWrap));
        var width = block.Width + (2 * chipMetrics.PaddingX);
        var height = chipMetrics.Height;
        var chip = new GeoRect(anchor.X - (width * Half), anchor.Y - (height * Half), width, height);
        output.Add(new ExportRectPrimitive(ExportPrimitiveRole.WireLabelChip, wire.Id, chip, Metrics.ChipCornerRadius, context.ChipBackground, null));
        var origin = new GeoPoint(anchor.X - (block.Width * Half), anchor.Y - (block.Height * Half));
        var color = TextColor(wire.TextStyle.TextColor, context.Colors.TextSecondary, context.Colors.Theme);
        var lines = Place(block, origin, block.Width, ExportTextAlignment.Left);
        output.Add(new ExportTextPrimitive(ExportPrimitiveRole.WireLabel, wire.Id, wire.Label, font, color, ExportTextAlignment.Left, lines, null));
    }
}
