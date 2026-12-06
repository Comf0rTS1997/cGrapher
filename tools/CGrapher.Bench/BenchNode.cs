namespace CGrapher.Bench;

/// <summary>One generated node, written to the .cgraph file as-is.</summary>
internal sealed class BenchNode
{
    public required string Id { get; init; }

    public required string Kind { get; init; }

    public required double X { get; init; }

    public required double Y { get; init; }

    public required double Width { get; init; }

    public required double Height { get; init; }

    public required string Label { get; init; }

    public required string Color { get; init; }

    public string? ParentId { get; set; }

    public bool Bold { get; init; }

    public bool Italic { get; init; }

    public bool Underline { get; init; }

    public string? TextColor { get; init; }

    public string? ImageId { get; init; }

    public string ImageMode { get; init; } = "icon";

    public bool IsSection => Kind == BenchDiagramGenerator.SectionKind;

    public double Area => Width * Height;

    public double CenterX => X + (Width / 2);

    public double CenterY => Y + (Height / 2);

    public bool ContainsPoint(double x, double y) => x >= X && x <= X + Width && y >= Y && y <= Y + Height;

    public bool ContainsBox(BenchNode other) =>
        other.X >= X && other.Y >= Y && other.X + other.Width <= X + Width && other.Y + other.Height <= Y + Height;
}
