using CGrapher.Core.Geometry;

namespace CGrapher.Core.Export;

/// <summary>Label text already broken into placed lines; Clip, when set, cuts off text outside the label box like the canvas.</summary>
public sealed class ExportTextPrimitive : ExportPrimitive
{
    public ExportTextPrimitive(
        ExportPrimitiveRole role,
        string? sourceId,
        string text,
        ExportFont font,
        ExportColor color,
        ExportTextAlignment alignment,
        IReadOnlyList<ExportTextLine> lines,
        GeoRect? clip)
        : base(role, sourceId, TextBounds(lines, clip))
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(font);
        Text = text;
        Font = font;
        Color = color;
        Alignment = alignment;
        Lines = lines;
        Clip = clip;
    }

    /// <summary>The whole label as written, for accessibility and search; drawing uses <see cref="Lines"/>.</summary>
    public string Text { get; }

    public ExportFont Font { get; }

    public ExportColor Color { get; }

    /// <summary>How the lines were aligned; centred lines are centred on their boxes, which helps when a viewer substitutes the font.</summary>
    public ExportTextAlignment Alignment { get; }

    public IReadOnlyList<ExportTextLine> Lines { get; }

    public GeoRect? Clip { get; }

    internal override ExportPrimitive Offset(double dx, double dy) => new ExportTextPrimitive(
        Role,
        SourceId,
        Text,
        Font,
        Color,
        Alignment,
        Lines.Select(line => line.Offset(dx, dy)).ToArray(),
        Clip?.Offset(dx, dy));

    private static GeoRect TextBounds(IReadOnlyList<ExportTextLine> lines, GeoRect? clip)
    {
        ArgumentNullException.ThrowIfNull(lines);
        var bounds = GeoRect.Union(lines.Select(line => line.Box)) ?? throw new ArgumentException("Text needs at least one line.", nameof(lines));
        return clip is { } box ? ExportGeometry.Intersect(bounds, box) : bounds;
    }
}
