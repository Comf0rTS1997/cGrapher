using System.Numerics;
using CGrapher.Core.Geometry;
using CGrapher.Core.Model;
using CGrapher.Core.Routing;
using CGrapher.Core.Sections;
using CGrapher.Core.Spatial;
using Microsoft.Graphics.Canvas;
using Microsoft.Graphics.Canvas.Geometry;

namespace CGrapher.App.Canvas;

/// <summary>Win2D geometry for node outlines, routed wires and overlay paths, rebuilt only when their inputs change.</summary>
internal sealed class CanvasGeometryCache
{
    // Reserved ids start with a character node and wire ids never use.
    private const string DraftId = "#draft";
    private const string LinkId = "#link";
    private const string PendingId = "#pending";
    private const char ReservedPrefix = '#';

    /// <summary>Extra world width of the selection halo around a wire.</summary>
    public const double HaloExtraWidth = 8;
    // Width of the round outline that softens arrowhead corners, in world units.
    private const float ArrowOutlineWidth = 1;

    private readonly CanvasKeyedCache<string, CanvasOutlineKey, CanvasNodeOutline> outlines = new();
    private readonly CanvasKeyedCache<string, CanvasWireKey, CanvasWireVisual> wires = new();
    private readonly CanvasKeyedCache<string, GeoPath, CanvasGeometry> paths = new();
    private readonly CanvasKeyedCache<string, GeoRect, CanvasGeometry> sectionClips = new();
    private readonly CanvasStrokeStyles strokes;
    private readonly IWireLabelMeasurer labels;
    private CanvasDevice device;

    /// <summary>Wire bounds take label chips at the width the measurer reports, so long chips are not culled at the view edge.</summary>
    public CanvasGeometryCache(CanvasDevice device, CanvasStrokeStyles strokes, IWireLabelMeasurer labels)
    {
        this.device = device;
        this.strokes = strokes;
        this.labels = labels;
    }

    /// <summary>Number of cached node and wire entries.</summary>
    public int Count => outlines.Count + wires.Count + sectionClips.Count;

    /// <summary>Node-local outline (and cylinder rim) for the node's kind and size.</summary>
    public CanvasNodeOutline Outline(DiagramNode node) =>
        outlines.GetOrCreate(node.Id, new CanvasOutlineKey(node.Kind, node.Width, node.Height), device, CreateOutline);

    /// <summary>Outline of the shape being drawn, at the origin.</summary>
    public CanvasNodeOutline Draft(DiagramNodeKind kind, double width, double height) =>
        outlines.GetOrCreate(DraftId, new CanvasOutlineKey(kind, width, height), device, CreateOutline);

    /// <summary>Win2D path and arrowheads of a routed wire, rebuilt only when the index routed it again or its label font changed.</summary>
    public CanvasWireVisual Wire(SpatialWireEntry entry, DiagramTextMetrics metrics)
    {
        // Unlabelled wires ignore the fonts, so a new default font rebuilds only the labelled ones.
        var labelMetrics = entry.Wire.Label.Length == 0 ? null : metrics;
        return wires.GetOrCreate(entry.Wire.Id, new CanvasWireKey(entry.Wire, entry.Geometry, labelMetrics), (device, strokes, labels), CreateWire);
    }

    /// <summary>World-space rounded rectangle the section clips its contents to.</summary>
    public CanvasGeometry SectionClip(DiagramNode section) =>
        sectionClips.GetOrCreate(section.Id, section.Bounds, device, CreateSectionClip);

    /// <summary>Dashed preview of the wire being dragged.</summary>
    public CanvasGeometry LinkPath(GeoPath path) => paths.GetOrCreate(LinkId, path, device, CreatePath);

    /// <summary>Dashed preview of the wire waiting for the shape picker.</summary>
    public CanvasGeometry PendingPath(GeoPath path) => paths.GetOrCreate(PendingId, path, device, CreatePath);

    public void Reset(CanvasDevice newDevice)
    {
        Clear();
        device = newDevice;
    }

    /// <summary>Drops cached geometry of nodes and wires that left the document.</summary>
    public void Prune(DiagramDocument document)
    {
        outlines.RemoveWhere(id => id[0] != ReservedPrefix && document.FindNode(id) is null);
        wires.RemoveWhere(id => document.FindWire(id) is null);
        sectionClips.RemoveWhere(id => document.FindNode(id) is null);
    }

    /// <summary>Keeps each kind of geometry to the most recently drawn entries.</summary>
    public void Trim(int capacity)
    {
        outlines.Trim(capacity);
        wires.Trim(capacity);
        sectionClips.Trim(capacity);
    }

    public void Clear()
    {
        outlines.Clear();
        wires.Clear();
        paths.Clear();
        sectionClips.Clear();
    }

    private static CanvasNodeOutline CreateOutline(CanvasOutlineKey key, CanvasDevice device)
    {
        var shape = CanvasPathGeometry.Create(device, ShapeOutline.Build(key.Kind, key.Width, key.Height));
        var rim = key.Kind == DiagramNodeKind.Cylinder ? CanvasPathGeometry.Create(device, ShapeOutline.CylinderRim(key.Width, key.Height)) : null;
        return new CanvasNodeOutline(shape, rim);
    }

    private static CanvasWireVisual CreateWire(CanvasWireKey key, (CanvasDevice Device, CanvasStrokeStyles Strokes, IWireLabelMeasurer Labels) state)
    {
        var device = state.Device;
        var geometry = key.Geometry;
        var path = CanvasPathGeometry.Create(device, geometry.Path);
        var arrows = geometry.ArrowHeads.Select(head => ArrowShape(device, head, state.Strokes)).ToArray();
        var dashes = key.Wire.Dashed ? CanvasDashedPieces.Create(device, geometry.Path, key.Wire.Width, state.Strokes) : null;
        var label = key.LabelMetrics is { } metrics ? geometry.LabelBox(state.Labels.WireLabelWidth(key.Wire, metrics), LabelHeight(key.Wire, metrics)) : (GeoRect?)null;
        return new CanvasWireVisual(geometry, path, arrows, WireBounds(key, geometry, path, label), dashes);
    }

    // As tall as the label box the spatial index files, which large fonts make taller than the fixed one.
    private static double LabelHeight(DiagramWire wire, DiagramTextMetrics metrics) => Math.Max(WireGeometry.LabelHeight, metrics.WireChip(wire.TextStyle).Height);

    // Covers the halo, the arrow tips past the shortened path and the label chip, for culling.
    private static GeoRect WireBounds(CanvasWireKey key, WireGeometry geometry, CanvasGeometry path, GeoRect? label)
    {
        var terminals = GeoRect.FromCorners(geometry.Terminals.Start, geometry.Terminals.End);
        var stroke = CanvasPathGeometry.Union(CanvasPathGeometry.ToGeoRect(path.ComputeBounds()), terminals)
            .Inflate(WireArrowHead.Length(key.Wire.Width) + (HaloExtraWidth / 2));
        return label is { } chip ? CanvasPathGeometry.Union(stroke, chip) : stroke;
    }

    // The design fills the arrowhead and rounds it with a thin outline; one shape covering both is one fill per frame instead of a fill and a stroke.
    private static CanvasGeometry ArrowShape(CanvasDevice device, WireArrowHead head, CanvasStrokeStyles strokes)
    {
        using var polygon = CanvasGeometry.CreatePolygon(device, head.Points.Select(CanvasPathGeometry.ToVector).ToArray());
        using var outline = polygon.Stroke(ArrowOutlineWidth, strokes.Round);
        return polygon.CombineWith(outline, Matrix3x2.Identity, CanvasGeometryCombine.Union);
    }

    private static CanvasGeometry CreatePath(GeoPath path, CanvasDevice device) => CanvasPathGeometry.Create(device, path);

    private static CanvasGeometry CreateSectionClip(GeoRect bounds, CanvasDevice device) => CanvasPathGeometry.Create(device, SectionClipPath.Outline(bounds));

    private readonly record struct CanvasOutlineKey(DiagramNodeKind Kind, double Width, double Height);

    // Geometry and metrics compare by reference: the spatial index routes a wire again exactly when it or its nodes changed, and settings replace the metrics on every font change.
    private readonly record struct CanvasWireKey(DiagramWire Wire, WireGeometry Geometry, DiagramTextMetrics? LabelMetrics);
}
