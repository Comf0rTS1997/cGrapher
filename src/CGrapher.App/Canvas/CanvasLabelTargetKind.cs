namespace CGrapher.App.Canvas;

/// <summary>What the in-place label editor is editing; each kind has its own placement and chip style.</summary>
internal enum CanvasLabelTargetKind
{
    /// <summary>A shape or text node label, laid out in world space and scaled with the zoom.</summary>
    Shape,

    /// <summary>A wire label chip, in world space.</summary>
    Wire,

    /// <summary>A section title chip, in screen space at a constant size.</summary>
    Section,
}
