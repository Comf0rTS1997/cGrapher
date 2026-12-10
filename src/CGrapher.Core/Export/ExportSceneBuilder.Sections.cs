using CGrapher.Core.Camera;
using CGrapher.Core.Geometry;
using CGrapher.Core.Model;
using CGrapher.Core.Sections;
using Metrics = CGrapher.Core.Export.ExportCanvasMetrics;

namespace CGrapher.Core.Export;

public sealed partial class ExportSceneBuilder
{
    // Mirrors CanvasRendererSections: translucent rounded fill with a translucent hairline.
    private static void AddSections(List<ExportPrimitive> output, ExportSceneContext context, IReadOnlyList<DiagramNode> sections)
    {
        foreach (var section in sections)
        {
            var swatch = context.Swatch(section.Color);
            var fill = ExportColor.FromRgb(swatch.Fill).WithOpacity(SectionMetrics.FillOpacity);
            var stroke = ExportStroke.Plain(ExportColor.FromRgb(swatch.Stroke).WithOpacity(SectionMetrics.StrokeOpacity), Metrics.SectionStrokeWidth);
            output.Add(new ExportRectPrimitive(ExportPrimitiveRole.Section, section.Id, section.Bounds, SectionMetrics.CornerRadius, fill, stroke));
        }
    }

    private void AddSectionTitles(List<ExportPrimitive> output, ExportSceneContext context, IReadOnlyList<DiagramNode> sections)
    {
        // An untouched camera maps world onto screen one to one, so titles land where the canvas draws them at 100 %.
        var camera = new CameraState();
        foreach (var section in sections)
        {
            if (SectionTitleLayout.ScreenBounds(section, camera, context.TextMetrics) is { } box)
            {
                AddSectionTitle(output, context, section, box);
            }
        }
    }

    // Mirrors CanvasRendererTitles.DrawSectionTitle for an unselected section.
    private void AddSectionTitle(List<ExportPrimitive> output, ExportSceneContext context, DiagramNode section, GeoRect box)
    {
        var title = section.Label.Length > 0 ? section.Label : Metrics.UntitledSection;
        var chipMetrics = context.TextMetrics.SectionChip;
        var font = new ExportFont(context.TextMetrics.FamilyOf(section), chipMetrics.FontSize, ExportFont.SemiBoldWeight, false, false);
        var natural = LayoutText(new ExportTextRequest(title, font, double.PositiveInfinity, ExportTextWrapping.NoWrap));
        var padding = chipMetrics.PaddingX;
        var height = chipMetrics.Height;
        var trimmed = natural.Width + (2 * padding) > box.Width;
        var rect = new GeoRect(box.X, box.Y + ((box.Height - height) * Half), trimmed ? box.Width : natural.Width + (2 * padding), height);
        var textWidth = rect.Width - (2 * padding);
        var block = trimmed ? LayoutText(new ExportTextRequest(title, font, textWidth, ExportTextWrapping.NoWrapTrimmed)) : natural;

        var swatch = context.Swatch(section.Color);
        var stroke = ExportColor.FromRgb(swatch.Stroke);
        var ringInset = Metrics.TitleRingWidth * Half;
        var ring = ExportStroke.Plain(stroke.WithOpacity(Metrics.TitleRingOpacity), Metrics.TitleRingWidth);
        output.Add(new ExportRectPrimitive(ExportPrimitiveRole.SectionTitleChip, section.Id, rect, Metrics.ChipCornerRadius, ExportColor.FromRgb(swatch.Fill), null));
        output.Add(new ExportRectPrimitive(ExportPrimitiveRole.SectionTitleRing, section.Id, rect.Inflate(-ringInset), Metrics.ChipCornerRadius - ringInset, null, ring));
        var origin = new GeoPoint(rect.X + padding, rect.Y + ((height - natural.Height) * Half));
        var lines = Place(block, origin, textWidth, ExportTextAlignment.Left);
        output.Add(new ExportTextPrimitive(ExportPrimitiveRole.SectionTitle, section.Id, title, font, stroke, ExportTextAlignment.Left, lines, null));
    }
}
