using CGrapher.Core.Snapping;

namespace CGrapher.Core.Editing;

/// <summary>Live move state for the overlay: guides to draw and the section that would receive the drop.</summary>
public sealed record DiagramEditorMoveFeedback(bool HasMoved, string? DropTargetId, IReadOnlyList<SnapGuideLine> Guides)
{
    public static DiagramEditorMoveFeedback NotMoved { get; } = new(false, null, []);
}
