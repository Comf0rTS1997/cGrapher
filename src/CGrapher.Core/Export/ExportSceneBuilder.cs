using CGrapher.Core.Camera;
using CGrapher.Core.Geometry;
using CGrapher.Core.Model;
using CGrapher.Core.Palette;
using Metrics = CGrapher.Core.Export.ExportCanvasMetrics;

namespace CGrapher.Core.Export;

/// <summary>Builds export scenes: the canvas's drawing at 100 % without the interaction overlay, in export coordinates.</summary>
public sealed partial class ExportSceneBuilder
{
    private const double Half = .5;

    private readonly IExportTextLayout textLayout;

    public ExportSceneBuilder(IExportTextLayout textLayout)
    {
        ArgumentNullException.ThrowIfNull(textLayout);
        this.textLayout = textLayout;
    }

    /// <summary>Validates the options and lays the scoped objects out in the canvas's layer order; throws <see cref="ExportException"/> when there is nothing to export.</summary>
    public ExportScene Build(ExportSceneRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(request.Document);
        ArgumentNullException.ThrowIfNull(request.SelectedIds);
        ArgumentNullException.ThrowIfNull(request.Options);
        ArgumentNullException.ThrowIfNull(request.TextMetrics);
        request.Options.EnsureValid();
        var common = request.Options.Common;
        var colors = ExportSceneColors.For(common.ResolveTheme(request.AppTheme));
        var background = request.Options.ResolveBackground(colors);
        var content = ExportSelection.Resolve(request.Document, common.Scope, request.SelectedIds);
        var drawn = Draw(new ExportSceneContext(request.Document, colors, background ?? colors.Background, request.TextMetrics), content);
        var contentBounds = ContentBounds(drawn, content);
        var area = ExportGeometry.SnapOut(contentBounds.Inflate(common.Padding));
        var exportArea = new GeoRect(0, 0, area.Width, area.Height);
        var primitives = new List<ExportPrimitive>();
        if (background is { } fill)
        {
            primitives.Add(new ExportRectPrimitive(ExportPrimitiveRole.Background, null, exportArea, 0, fill, null));
        }

        if (common.IncludeDots && !ExportSizing.OmitsDots(request.Options, area.Width, area.Height))
        {
            var scale = ExportSizing.OutputScale(request.Options, area.Width, area.Height);
            primitives.Add(CanvasDotGrid(exportArea, new GeoPoint(-area.X, -area.Y), colors, scale));
        }

        primitives.AddRange(drawn.Select(primitive => primitive.Offset(-area.X, -area.Y)));
        return new ExportScene(area, contentBounds, colors.Theme, background, primitives);
    }

    // The canvas's layer order: sections, wires, shapes, then section titles over everything.
    private List<ExportPrimitive> Draw(ExportSceneContext context, ExportSceneContent content)
    {
        var output = new List<ExportPrimitive>();
        AddSections(output, context, content.Sections);
        AddWires(output, context, content.Wires);
        AddShapes(output, context, content.Shapes);
        AddSectionTitles(output, context, content.Sections);
        return output;
    }

    // Only empty text nodes draw nothing; their boxes still define the area so the export is never empty.
    private static GeoRect ContentBounds(IReadOnlyList<ExportPrimitive> drawn, ExportSceneContent content) =>
        GeoRect.Union(drawn.Select(primitive => primitive.Bounds))
        ?? GeoRect.Union(content.Shapes.Select(node => node.Bounds))
        ?? throw new InvalidOperationException("The export content drew nothing and has no nodes.");

    /// <summary>The canvas dot grid at 100 % over the area, drawn at the output scale.</summary>
    internal static ExportDotGridPrimitive CanvasDotGrid(GeoRect area, GeoPoint worldOrigin, ExportSceneColors colors, double outputScale) => new(
        area,
        worldOrigin,
        CameraMath.DotSpacing(Metrics.Zoom),
        Metrics.DotsPerMajor,
        Metrics.MinorDotRadius,
        colors.GridDot,
        Metrics.MajorDotRadius,
        colors.GridMajorDot,
        outputScale);

    private static ExportFont LabelFont(string family, double size, DiagramTextStyle style) =>
        new(family, size, style.Bold ? ExportFont.SemiBoldWeight : ExportFont.NormalWeight, style.Italic, style.Underline);

    private static ExportColor TextColor(DiagramColor? textColor, ExportColor automatic, PaletteTheme theme) =>
        PaletteResolver.TextColor(textColor, theme) is { } rgb ? ExportColor.FromRgb(rgb) : automatic;

    // DirectWrite centres each line on its own within the layout width, so centred text is placed line by line too.
    private static ExportTextLine[] Place(ExportTextBlock block, GeoPoint origin, double alignWidth, ExportTextAlignment alignment)
    {
        var lines = new ExportTextLine[block.Lines.Count];
        for (var i = 0; i < lines.Length; i++)
        {
            var line = block.Lines[i];
            var x = origin.X + (alignment == ExportTextAlignment.Center ? (alignWidth - line.Width) * Half : 0);
            lines[i] = new ExportTextLine(line.Text, new GeoRect(x, origin.Y + line.Top, line.Width, line.Height), origin.Y + line.Baseline);
        }

        return lines;
    }

    private ExportTextBlock LayoutText(ExportTextRequest request)
    {
        var block = textLayout.Layout(request) ?? throw new InvalidOperationException("The text layout returned no block.");
        if (block.Lines.Count == 0)
        {
            throw new InvalidOperationException($"The text layout returned no lines for '{request.Text}'.");
        }

        return block;
    }
}
