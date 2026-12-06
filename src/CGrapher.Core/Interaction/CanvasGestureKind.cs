namespace CGrapher.Core.Interaction;

/// <summary>Pointer gesture currently held on the canvas.</summary>
public enum CanvasGestureKind
{
    None,
    Pan,
    Move,
    Resize,
    Draw,
    Connect,
    Reconnect,
    Marquee,

    /// <summary>Press on a section body that becomes a selection click or, once dragged, a marquee.</summary>
    SectionPress,

    /// <summary>Press on a wire; it selects on press and does nothing while dragged.</summary>
    WirePress,
}
