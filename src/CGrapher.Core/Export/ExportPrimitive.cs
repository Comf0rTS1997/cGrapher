using CGrapher.Core.Geometry;

namespace CGrapher.Core.Export;

/// <summary>One drawing instruction of an export scene, in export coordinates (origin at the export area's top-left, y down).</summary>
public abstract class ExportPrimitive
{
    // Private protected keeps the set of primitive kinds closed, so every writer can handle all of them.
    private protected ExportPrimitive(ExportPrimitiveRole role, string? sourceId, GeoRect bounds)
    {
        Role = role;
        SourceId = sourceId;
        Bounds = bounds;
    }

    public ExportPrimitiveRole Role { get; }

    /// <summary>Id of the node or wire the primitive comes from, or null for the background and dot grid.</summary>
    public string? SourceId { get; }

    /// <summary>Area the primitive can paint, strokes and clipping included.</summary>
    public GeoRect Bounds { get; }

    internal abstract ExportPrimitive Offset(double dx, double dy);
}
