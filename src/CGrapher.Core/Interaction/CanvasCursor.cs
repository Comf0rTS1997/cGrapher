namespace CGrapher.Core.Interaction;

/// <summary>Pointer cursor the canvas should show.</summary>
public enum CanvasCursor
{
    Default,
    Move,
    Crosshair,
    Grab,
    Grabbing,
    ResizeNorthwestSoutheast,
    ResizeNortheastSouthwest,
    ResizeWestEast,
    ResizeNorthSouth,

    /// <summary>Clickable wire or wire label.</summary>
    Hand,
}
