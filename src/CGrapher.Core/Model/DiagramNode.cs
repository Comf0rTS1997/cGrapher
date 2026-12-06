using CGrapher.Core.Geometry;

namespace CGrapher.Core.Model;

/// <summary>Immutable shape, text or section on the canvas; position and size are in world units.</summary>
public sealed record DiagramNode
{
    public required string Id { get; init; }

    public required DiagramNodeKind Kind { get; init; }

    public double X { get; init; }

    public double Y { get; init; }

    public double Width { get; init; }

    public double Height { get; init; }

    public string Label { get; init; } = string.Empty;

    public DiagramColor Color { get; init; }

    /// <summary>Owning section id, or null at the top level.</summary>
    public string? ParentId { get; init; }

    public DiagramTextStyle TextStyle { get; init; }

    /// <summary>Id of an image in the document image store, or null.</summary>
    public string? ImageId { get; init; }

    public DiagramImageMode ImageMode { get; init; }

    public bool IsSection => Kind == DiagramNodeKind.Section;

    public GeoRect Bounds => new(X, Y, Width, Height);

    public GeoPoint Center => Bounds.Center;

    public DiagramNode WithPosition(double x, double y) => this with
    {
        X = x,
        Y = y,
    };

    public DiagramNode Translate(double dx, double dy) => WithPosition(X + dx, Y + dy);

    public DiagramNode WithBounds(GeoRect bounds) => this with
    {
        X = bounds.X,
        Y = bounds.Y,
        Width = bounds.Width,
        Height = bounds.Height,
    };

    public DiagramNode WithParent(string? parentId) => this with
    {
        ParentId = parentId,
    };

    public DiagramNode WithLabel(string label) => this with
    {
        Label = label,
    };

    public DiagramNode WithColor(DiagramColor color) => this with
    {
        Color = color,
    };

    public DiagramNode WithTextStyle(DiagramTextStyle textStyle) => this with
    {
        TextStyle = textStyle,
    };

    public DiagramNode WithImage(string? imageId, DiagramImageMode imageMode) => this with
    {
        ImageId = imageId,
        ImageMode = imageMode,
    };
}
