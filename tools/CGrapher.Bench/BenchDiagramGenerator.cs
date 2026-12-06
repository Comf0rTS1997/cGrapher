using System.Globalization;

namespace CGrapher.Bench;

/// <summary>Seeded generator of large realistic diagrams: nested sections, every shape kind, varied labels, images and every wire style.</summary>
internal sealed partial class BenchDiagramGenerator
{
    public const string SectionKind = "section";

    // Shapes sit one per slot on a grid; sections cover blocks of slots, so containment follows from the slot ranges.
    private const double SlotWidth = 200;
    private const double SlotHeight = 140;
    private const double EmptySlotRatio = .1;

    // Slot columns per row, which makes the world roughly 1.6 times wider than tall.
    private const double SlotAspect = 1.12;

    // A section tree fills a tile and leaves a one-slot border, so trees never touch.
    private const int TileColumns = 16;
    private const int TileRows = 12;
    private const int TreeColumns = 14;
    private const int TreeRows = 10;
    private const int TreeInset = 1;
    private const int TwoBranches = 2;
    private const int SlotRowShift = 32;
    private const int MinBranchColumns = 3;
    private const double SectionHeader = 40;
    private const double SectionPadding = 10;

    private static readonly int[] treeDepths = [2, 3, 4, 4, 4];
    private static readonly int[] treeBranches = [1, 2, 2];

    private readonly BenchDiagramSpec spec;
    private readonly Random random;
    private readonly List<BenchNode> sections = [];
    private readonly List<BenchNode> shapes = [];
    private readonly List<BenchWire> wires = [];
    private readonly Dictionary<long, BenchNode> shapeBySlot = [];
    private readonly List<BenchImage> images = [];
    private int columns;
    private int rows;
    private int nextNodeId;

    private BenchDiagramGenerator(BenchDiagramSpec spec)
    {
        this.spec = spec;
        random = new Random(spec.Seed);
    }

    /// <summary>Builds the diagram described by the spec; the same spec always yields the same diagram.</summary>
    public static BenchDiagram Generate(BenchDiagramSpec spec)
    {
        ArgumentNullException.ThrowIfNull(spec);
        var generator = new BenchDiagramGenerator(spec);
        generator.SizeGrid();
        generator.AddImages();
        generator.AddSections();
        generator.AddShapes();
        generator.AssignParents();
        generator.AddWires();
        return new BenchDiagram(spec, [.. generator.sections, .. generator.shapes], generator.wires, generator.images);
    }

    private static long SlotKey(int column, int row) => ((long)row << SlotRowShift) | (uint)column;

    private string NextNodeId() => string.Create(CultureInfo.InvariantCulture, $"n{++nextNodeId}");

    private void SizeGrid()
    {
        var shapeCount = spec.NodeCount - spec.SectionCount;
        var slots = shapeCount / (1 - EmptySlotRatio);
        columns = (int)Math.Ceiling(Math.Sqrt(slots * SlotAspect));
        rows = (int)Math.Ceiling(slots / columns);
    }

    private void AddSections()
    {
        var tiles = new List<(int Column, int Row)>();
        for (var row = 0; row + TileRows <= rows; row += TileRows)
        {
            for (var column = 0; column + TileColumns <= columns; column += TileColumns)
            {
                tiles.Add((column, row));
            }
        }

        random.Shuffle(System.Runtime.InteropServices.CollectionsMarshal.AsSpan(tiles));
        foreach (var (column, row) in tiles)
        {
            if (sections.Count >= spec.SectionCount)
            {
                return;
            }

            var depth = treeDepths[random.Next(treeDepths.Length)];
            var branches = treeBranches[random.Next(treeBranches.Length)];
            var left = column + TreeInset;
            var top = row + TreeInset;
            AddSectionTree(new SlotRange(left, top, left + TreeColumns - 1, top + TreeRows - 1), 1, depth, branches);
        }
    }

    // Children sit one slot inside their parent; two children leave a gap of at least one slot between them.
    private void AddSectionTree(SlotRange range, int depth, int maxDepth, int branches)
    {
        if (sections.Count >= spec.SectionCount)
        {
            return;
        }

        sections.Add(SectionNode(range));
        var inner = range.Shrink(TreeInset);
        if (depth >= maxDepth || inner.Columns < 1 || inner.Rows < 1)
        {
            return;
        }

        if (branches == TwoBranches && inner.Columns >= MinBranchColumns)
        {
            var half = (inner.Columns - 1) / 2;
            AddSectionTree(inner with { Right = inner.Left + half - 1 }, depth + 1, maxDepth, 1);
            AddSectionTree(inner with { Left = inner.Right - half + 1 }, depth + 1, maxDepth, 1);
            return;
        }

        AddSectionTree(inner, depth + 1, maxDepth, 1);
    }

    private BenchNode SectionNode(SlotRange range) => new()
    {
        Id = NextNodeId(),
        Kind = SectionKind,
        X = (range.Left * SlotWidth) - SectionPadding,
        Y = (range.Top * SlotHeight) - SectionHeader,
        Width = (range.Columns * SlotWidth) + (2 * SectionPadding),
        Height = (range.Rows * SlotHeight) + SectionHeader + SectionPadding,
        Label = Words(1, 3),
        Color = PaletteColor(),
    };

    // The editor's rule: a shape belongs to the smallest section containing its centre, a section to the smallest one enclosing it.
    private void AssignParents()
    {
        foreach (var shape in shapes)
        {
            shape.ParentId = Smallest(sections.Where(section => section.ContainsPoint(shape.CenterX, shape.CenterY)))?.Id;
        }

        foreach (var section in sections)
        {
            section.ParentId = Smallest(sections.Where(other => other != section && other.ContainsBox(section) && other.Area > section.Area))?.Id;
        }
    }

    private static BenchNode? Smallest(IEnumerable<BenchNode> candidates) => candidates.MinBy(candidate => candidate.Area);

    private readonly record struct SlotRange(int Left, int Top, int Right, int Bottom)
    {
        public int Columns => Right - Left + 1;

        public int Rows => Bottom - Top + 1;

        public SlotRange Shrink(int slots) => new(Left + slots, Top + slots, Right - slots, Bottom - slots);
    }
}
