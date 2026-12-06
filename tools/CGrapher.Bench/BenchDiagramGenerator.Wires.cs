using System.Globalization;

namespace CGrapher.Bench;

internal sealed partial class BenchDiagramGenerator
{
    // Most wires join neighbours a couple of slots apart; some cross the diagram and a few end loose.
    private const int NeighbourReach = 2;
    private const double FarWireRatio = .07;
    private const double LooseWireRatio = .03;
    private const double LooseReach = 120;
    private const double FixedSideRatio = .4;
    private const double DashedRatio = .15;
    private const double ArrowStartRatio = .1;
    private const double ArrowEndRatio = .85;
    private const double WireLabelRatio = .2;
    private const double ColoredWireRatio = .4;
    private const int MaxNeighbourAttempts = 16;

    private static readonly string[] sides = ["north", "east", "south", "west"];
    private static readonly (string Routing, int Weight)[] routings = [("elbow", 50), ("curved", 25), ("straight", 25)];
    private static readonly double[] wireWidths = [1, 1.5, 2, 2, 2, 2.5, 3, 4];

    private void AddWires()
    {
        for (var i = 0; i < spec.WireCount; i++)
        {
            var from = shapes[random.Next(shapes.Count)];
            var roll = random.NextDouble();
            var to = roll < LooseWireRatio ? null : roll < LooseWireRatio + FarWireRatio ? shapes[random.Next(shapes.Count)] : Neighbour(from);
            wires.Add(Wire(i + 1, from, to));
        }
    }

    private BenchNode Neighbour(BenchNode from)
    {
        var column = (int)(from.CenterX / SlotWidth);
        var row = (int)(from.CenterY / SlotHeight);
        for (var attempt = 0; attempt < MaxNeighbourAttempts; attempt++)
        {
            var dx = random.Next(-NeighbourReach, NeighbourReach + 1);
            var dy = random.Next(-NeighbourReach, NeighbourReach + 1);
            if ((dx != 0 || dy != 0) && shapeBySlot.TryGetValue(SlotKey(column + dx, row + dy), out var neighbour) && neighbour != from)
            {
                return neighbour;
            }
        }

        return shapes[random.Next(shapes.Count)];
    }

    private BenchWire Wire(int index, BenchNode from, BenchNode? to)
    {
        var looseX = from.CenterX + Signed(LooseReach) + LooseReach;
        var looseY = from.CenterY + Signed(LooseReach);
        var bold = random.NextDouble() < BoldRatio;
        return new BenchWire
        {
            Id = string.Create(CultureInfo.InvariantCulture, $"w{index}"),
            FromNodeId = from.Id,
            FromSide = Side(),
            FromX = 0,
            FromY = 0,
            ToNodeId = to?.Id,
            ToSide = to is null ? null : Side(),
            ToX = Math.Round(looseX),
            ToY = Math.Round(looseY),
            Routing = Weighted(routings),
            Color = random.NextDouble() < ColoredWireRatio ? PaletteColor() : "gray",
            Width = wireWidths[random.Next(wireWidths.Length)],
            Dashed = random.NextDouble() < DashedRatio,
            ArrowStart = random.NextDouble() < ArrowStartRatio,
            ArrowEnd = random.NextDouble() < ArrowEndRatio,
            Label = random.NextDouble() < WireLabelRatio ? Words(1, 3) : string.Empty,
            Bold = bold,
            Italic = !bold && random.NextDouble() < ItalicRatio,
        };
    }

    private string? Side() => random.NextDouble() < FixedSideRatio ? sides[random.Next(sides.Length)] : null;
}
