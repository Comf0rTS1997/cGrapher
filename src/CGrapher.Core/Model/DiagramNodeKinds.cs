namespace CGrapher.Core.Model;

/// <summary>Per-kind metadata from the approved design.</summary>
public static class DiagramNodeKinds
{
    // Indexed by DiagramNodeKind.
    private static readonly DiagramNodeKindInfo[] infos =
    [
        new(DiagramNodeKind.Rectangle, "Rectangle", 160, 80),
        new(DiagramNodeKind.RoundedRectangle, "Rounded rectangle", 160, 80),
        new(DiagramNodeKind.Ellipse, "Ellipse", 150, 90),
        new(DiagramNodeKind.Diamond, "Diamond", 160, 110),
        new(DiagramNodeKind.Hexagon, "Hexagon", 160, 90),
        new(DiagramNodeKind.Parallelogram, "Parallelogram", 170, 80),
        new(DiagramNodeKind.Cylinder, "Cylinder", 120, 110),
        new(DiagramNodeKind.Text, "Text", 160, 40),
        new(DiagramNodeKind.Section, "Section", 480, 320),
    ];

    /// <summary>Every kind, sections last.</summary>
    public static IReadOnlyList<DiagramNodeKindInfo> All => infos;

    /// <summary>Connectable shape kinds in toolbox and picker order (everything but sections).</summary>
    public static IReadOnlyList<DiagramNodeKind> Shapes { get; } =
        infos.Select(info => info.Kind).Where(kind => kind != DiagramNodeKind.Section).ToArray();

    public static DiagramNodeKindInfo Get(DiagramNodeKind kind)
    {
        if (!Enum.IsDefined(kind))
        {
            throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unknown node kind.");
        }

        return infos[(int)kind];
    }
}
