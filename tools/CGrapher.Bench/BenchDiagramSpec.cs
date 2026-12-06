using System.Globalization;

namespace CGrapher.Bench;

/// <summary>Size and seed of one generated benchmark diagram.</summary>
internal sealed record BenchDiagramSpec(string Name, int NodeCount, int WireCount, int SectionCount, int Seed)
{
    // About one section per fifty nodes gives the agreed 200 sections at 10,000 nodes.
    private const int NodesPerSection = 50;
    private const int BaseSeed = 20261204;
    private const int NodesPerThousand = 1000;

    /// <summary>Equal node and wire counts with sections in proportion, seeded by size so every run builds the same file.</summary>
    public static BenchDiagramSpec ForSize(int nodeCount)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(nodeCount, NodesPerSection);
        var name = string.Create(CultureInfo.InvariantCulture, $"bench-{nodeCount / NodesPerThousand}k");
        return new BenchDiagramSpec(name, nodeCount, nodeCount, nodeCount / NodesPerSection, BaseSeed + nodeCount);
    }
}
