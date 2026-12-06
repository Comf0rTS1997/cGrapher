namespace CGrapher.Core.Interaction;

/// <summary>Overlay sizes in screen pixels from the approved design; the overlay converts them to world units.</summary>
public static class CanvasOverlayMetrics
{
    /// <summary>Gap between a selected node and its outline.</summary>
    public const double SelectionInset = 3;

    public const double SelectionCornerRadius = 4;

    /// <summary>Gap between the selected nodes and the dashed multi-selection box.</summary>
    public const double SelectionBoxInset = 10;

    public const double HandleCornerRadius = 2;

    public const double PortRadius = 4.5;

    public const double HotPortRadius = 6;

    /// <summary>Gap between a link target node and its highlight.</summary>
    public const double LinkTargetInset = 5;

    public const double LinkTargetCornerRadius = 8;

    /// <summary>Radius of the dot marking a pending wire end.</summary>
    public const double PendingDropRadius = 4;
}
