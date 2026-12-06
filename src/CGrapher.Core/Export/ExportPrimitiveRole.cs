namespace CGrapher.Core.Export;

/// <summary>What a primitive draws, for consumers that treat layers differently (PDF tags, tests) and for diagnostics.</summary>
public enum ExportPrimitiveRole
{
    Background,
    DotGrid,
    Section,
    Wire,
    WireArrowHead,
    WireLabelChip,
    WireLabel,

    /// <summary>A shape's fill, plus its outline when no image sits between them.</summary>
    Shape,

    /// <summary>A shape's outline drawn after its image.</summary>
    ShapeOutline,
    ShapeImage,

    /// <summary>The crossed-out box the canvas draws for an image that cannot be shown.</summary>
    MissingImage,
    CylinderRim,
    ShapeLabel,

    /// <summary>Group of one shape's primitives clipped to its ancestor sections.</summary>
    SectionClip,
    SectionTitleChip,
    SectionTitleRing,
    SectionTitle,
}
