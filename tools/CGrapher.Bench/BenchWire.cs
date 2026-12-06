namespace CGrapher.Bench;

/// <summary>One generated wire; a null node id makes that end loose at its point.</summary>
internal sealed class BenchWire
{
    public required string Id { get; init; }

    public required string? FromNodeId { get; init; }

    public required string? FromSide { get; init; }

    public required double FromX { get; init; }

    public required double FromY { get; init; }

    public required string? ToNodeId { get; init; }

    public required string? ToSide { get; init; }

    public required double ToX { get; init; }

    public required double ToY { get; init; }

    public required string Routing { get; init; }

    public required string Color { get; init; }

    public required double Width { get; init; }

    public bool Dashed { get; init; }

    public bool ArrowStart { get; init; }

    public bool ArrowEnd { get; init; }

    public required string Label { get; init; }

    public bool Bold { get; init; }

    public bool Italic { get; init; }
}
