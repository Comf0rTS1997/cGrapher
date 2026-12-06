using CGrapher.Core.Model;

namespace CGrapher.Core.Settings;

/// <summary>Tool metadata and keyboard shortcuts from the approved design.</summary>
public static class EditorTools
{
    // Indexed by EditorTool.
    private static readonly EditorToolInfo[] infos =
    [
        new(EditorTool.Select, "Select", 'V', null),
        new(EditorTool.Pan, "Pan", 'H', null),
        Draws(EditorTool.Section, DiagramNodeKind.Section, 'S'),
        new(EditorTool.Wire, "Wire", 'W', null),
        Draws(EditorTool.Rectangle, DiagramNodeKind.Rectangle, 'R'),
        Draws(EditorTool.RoundedRectangle, DiagramNodeKind.RoundedRectangle, 'U'),
        Draws(EditorTool.Ellipse, DiagramNodeKind.Ellipse, 'O'),
        Draws(EditorTool.Diamond, DiagramNodeKind.Diamond, 'D'),
        Draws(EditorTool.Hexagon, DiagramNodeKind.Hexagon, 'X'),
        Draws(EditorTool.Parallelogram, DiagramNodeKind.Parallelogram, 'P'),
        Draws(EditorTool.Cylinder, DiagramNodeKind.Cylinder, 'C'),
        Draws(EditorTool.Text, DiagramNodeKind.Text, 'T'),
    ];

    public static IReadOnlyList<EditorToolInfo> All => infos;

    public static EditorToolInfo Get(EditorTool tool)
    {
        if (!Enum.IsDefined(tool))
        {
            throw new ArgumentOutOfRangeException(nameof(tool), tool, "Unknown tool.");
        }

        return infos[(int)tool];
    }

    /// <summary>Tool bound to a shortcut key (case-insensitive), or null.</summary>
    public static EditorTool? FromShortcut(char key)
    {
        var upper = char.ToUpperInvariant(key);
        foreach (var info in infos)
        {
            if (info.ShortcutKey == upper)
            {
                return info.Tool;
            }
        }

        return null;
    }

    /// <summary>Tool that draws the node kind.</summary>
    public static EditorTool ForNodeKind(DiagramNodeKind kind)
    {
        foreach (var info in infos)
        {
            if (info.NodeKind == kind)
            {
                return info.Tool;
            }
        }

        throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unknown node kind.");
    }

    private static EditorToolInfo Draws(EditorTool tool, DiagramNodeKind kind, char key) =>
        new(tool, DiagramNodeKinds.Get(kind).DisplayName, key, kind);
}
