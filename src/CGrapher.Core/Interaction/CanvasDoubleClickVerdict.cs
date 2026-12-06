namespace CGrapher.Core.Interaction;

/// <summary>How the double-click detector judged a press, or a drag that broke a pending pair.</summary>
public enum CanvasDoubleClickVerdict
{
    /// <summary>The press cannot double click (another button, a draw tool or a held Space) and breaks any pending pair.</summary>
    Ineligible,

    /// <summary>No earlier press to pair with, so this press may start a pair.</summary>
    First,

    /// <summary>The press completed a double click.</summary>
    Paired,

    /// <summary>The press came later than the double-click time after the first press.</summary>
    TooLate,

    /// <summary>The press landed outside the double-click box centred on the first press.</summary>
    TooFar,

    /// <summary>The press is timestamped before the first press, so the two came from inconsistent clocks.</summary>
    OutOfOrder,

    /// <summary>The held first press travelled past the drag slop, so it can no longer start a double click.</summary>
    Dragged,
}
