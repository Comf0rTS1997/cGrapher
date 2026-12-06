namespace CGrapher.Core.Editing;

/// <summary>What an editor change affected; the UI refreshes only the matching parts.</summary>
[Flags]
public enum DiagramEditorChanges
{
    None = 0,

    /// <summary>Nodes, wires or custom colours changed, live or committed.</summary>
    Content = 1,

    /// <summary>The selected ids changed.</summary>
    Selection = 2,

    /// <summary>Undo, redo, paste availability or the dirty flag may have changed.</summary>
    Commands = 4,

    /// <summary>A whole document was created or loaded; the view should fit it.</summary>
    Document = 8,

    /// <summary>A running move, resize, draw or marquee was ended early by another command; drop its feedback.</summary>
    GestureInterrupted = 16,
}
