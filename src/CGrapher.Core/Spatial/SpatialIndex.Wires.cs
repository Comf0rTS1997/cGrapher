using System.Collections.ObjectModel;
using CGrapher.Core.Geometry;
using CGrapher.Core.Model;
using CGrapher.Core.Routing;

namespace CGrapher.Core.Spatial;

public sealed partial class SpatialIndex
{
    // Half of the canvas's widest selection halo beyond the stroke.
    private const double WireHaloMargin = 4;

    private readonly SpatialGrid wireGrid = new();
    private readonly HashSet<int> dirtyWires = [];
    private readonly Dictionary<string, List<int>> wiresByNode = new(StringComparer.Ordinal);
    private SpatialWireEntry[] wires = [];
    private ReadOnlyCollection<SpatialWireEntry> wiresView = ReadOnlyCollection<SpatialWireEntry>.Empty;
    private int wireOrderVersion = NoVersion;
    private IWireLabelMeasurer labelMeasurer = new WireLabelFixedMeasurer();
    private DiagramTextMetrics textMetrics = DiagramTextMetrics.Default;
    private bool labelsStale;

    /// <summary>Every wire routed against the current nodes, in z-order.</summary>
    public IReadOnlyList<SpatialWireEntry> Wires
    {
        get
        {
            Refresh();
            return wiresView;
        }
    }

    /// <summary>Measures label chips for the wire footprints; a fixed-width box until a canvas supplies its text measurement.</summary>
    public IWireLabelMeasurer LabelMeasurer => labelMeasurer;

    /// <summary>Files label chips at the widths the measurer reports; labelled wires are filed again on the next refresh.</summary>
    public void UseLabelMeasurer(IWireLabelMeasurer measurer)
    {
        ArgumentNullException.ThrowIfNull(measurer);
        if (ReferenceEquals(measurer, labelMeasurer))
        {
            return;
        }

        labelMeasurer = measurer;
        labelsStale = true;
    }

    /// <summary>Default fonts the label chips are measured and sized with.</summary>
    public DiagramTextMetrics TextMetrics => textMetrics;

    /// <summary>Measures and sizes label chips with these default fonts; labelled wires are filed again on the next refresh.</summary>
    public void UseTextMetrics(DiagramTextMetrics metrics)
    {
        ArgumentNullException.ThrowIfNull(metrics);
        if (ReferenceEquals(metrics, textMetrics))
        {
            return;
        }

        textMetrics = metrics;
        labelsStale = true;
    }

    /// <summary>The routed wire with the id, or null when no wire has it.</summary>
    public SpatialWireEntry? FindWire(string wireId)
    {
        ArgumentNullException.ThrowIfNull(wireId);
        Refresh();
        var index = document.WireIndexOf(wireId);
        return index < 0 ? null : wires[index];
    }

    /// <summary>Routed wires with an end attached to the node, in z-order.</summary>
    public IReadOnlyList<SpatialWireEntry> WiresAttachedTo(string nodeId)
    {
        ArgumentNullException.ThrowIfNull(nodeId);
        Refresh();
        return wiresByNode.TryGetValue(nodeId, out var attached) ? [.. attached.Distinct().Order().Select(index => wires[index])] : [];
    }

    /// <summary>Wires whose drawing (route, arrowheads, halo or label chip) reaches into the area, in z-order.</summary>
    public IReadOnlyList<SpatialWireEntry> WiresIntersecting(GeoRect area)
    {
        CollectWireHits(area);
        var hits = new SpatialWireEntry[hitIndices.Count];
        for (var i = 0; i < hits.Length; i++)
        {
            hits[i] = wires[hitIndices[i]];
        }

        return hits;
    }

    /// <summary>Replaces the list's contents with the wires whose drawing reaches into the area, in z-order, allocating nothing once the list has grown.</summary>
    public void WiresIntersecting(GeoRect area, List<SpatialWireEntry> results)
    {
        ArgumentNullException.ThrowIfNull(results);
        CollectWireHits(area);
        results.Clear();
        foreach (var index in hitIndices)
        {
            results.Add(wires[index]);
        }
    }

    private static GeoRect PointsBounds(IEnumerable<GeoPoint> points)
    {
        double left = double.PositiveInfinity, top = double.PositiveInfinity;
        double right = double.NegativeInfinity, bottom = double.NegativeInfinity;
        foreach (var point in points)
        {
            left = Math.Min(left, point.X);
            top = Math.Min(top, point.Y);
            right = Math.Max(right, point.X);
            bottom = Math.Max(bottom, point.Y);
        }

        return new GeoRect(left, top, right - left, bottom - top);
    }

    // A long wire is filed under the cells its route runs through, piece by piece, rather than under every cell of its box.
    private static GeoRect[] Footprint(WireGeometry geometry, double margin, GeoRect? label)
    {
        var pieces = new List<GeoRect>();
        GeoRect? current = null;
        var points = geometry.Polyline;
        for (var i = 1; i < points.Count; i++)
        {
            var count = Math.Max(1, (int)Math.Ceiling(points[i - 1].DistanceTo(points[i]) / SpatialGrid.CellSize));
            for (var piece = 0; piece < count; piece++)
            {
                var start = points[i - 1].Lerp(points[i], (double)piece / count);
                var end = points[i - 1].Lerp(points[i], (double)(piece + 1) / count);
                current = Grow(pieces, current, GeoRect.FromCorners(start, end), margin);
            }
        }

        current = Grow(pieces, current, GeoRect.FromCorners(geometry.Terminals.Start, geometry.Terminals.Start), margin);
        current = Grow(pieces, current, GeoRect.FromCorners(geometry.Terminals.End, geometry.Terminals.End), margin);
        pieces.Add(current.Value.Inflate(margin));
        if (label is { } box)
        {
            pieces.Add(box);
        }

        return [.. pieces];
    }

    // Merges the next piece into the running box while that stays within a cell, so a route is filed under few boxes.
    private static GeoRect Grow(List<GeoRect> pieces, GeoRect? current, GeoRect next, double margin)
    {
        if (current is not { } box)
        {
            return next;
        }

        var merged = Union(box, next);
        if (merged.Width <= SpatialGrid.CellSize && merged.Height <= SpatialGrid.CellSize)
        {
            return merged;
        }

        pieces.Add(box.Inflate(margin));
        return next;
    }

    private void CollectWireHits(GeoRect area)
    {
        Refresh();
        CollectCandidates(wireGrid, area);
        foreach (var index in candidates)
        {
            if (wires[index].Touches(area))
            {
                hitIndices.Add(index);
            }
        }

        hitIndices.Sort();
    }

    private void RefreshWires()
    {
        if (wireOrderVersion != document.WireOrderVersion)
        {
            RebuildWires();
            return;
        }

        var current = document.Wires;
        dirtyWires.Clear();
        for (var i = 0; i < current.Count; i++)
        {
            if (!ReferenceEquals(wires[i].Wire, current[i]) || (labelsStale && current[i].Label.Length > 0))
            {
                dirtyWires.Add(i);
            }
        }

        foreach (var nodeId in changedNodeIds)
        {
            if (wiresByNode.TryGetValue(nodeId, out var attached))
            {
                dirtyWires.UnionWith(attached);
            }
        }

        var attachmentsChanged = false;
        foreach (var index in dirtyWires)
        {
            attachmentsChanged |= UpdateWire(index, current[index]);
        }

        if (attachmentsChanged)
        {
            RebuildAttachments();
        }
    }

    /// <summary>Re-routes the wire when it or its nodes changed; returns true when its ends now attach to other nodes.</summary>
    private bool UpdateWire(int index, DiagramWire wire)
    {
        var old = wires[index];
        var updated = Entry(wire, old);
        if (ReferenceEquals(updated, old))
        {
            return false;
        }

        Remove(index, old);
        Insert(index, updated);
        changedWires.Add(old);
        changedWires.Add(updated);
        wires[index] = updated;
        return old.Wire.From.AttachedNodeId != wire.From.AttachedNodeId || old.Wire.To.AttachedNodeId != wire.To.AttachedNodeId;
    }

    // Unchanged wires keep their routes across reorders, additions and removals; survivors that changed their relative order change the drawing everywhere.
    private void RebuildWires()
    {
        var previous = new Dictionary<string, (SpatialWireEntry Entry, int Index)>(wires.Length, StringComparer.Ordinal);
        for (var i = 0; i < wires.Length; i++)
        {
            previous[wires[i].Wire.Id] = (wires[i], i);
        }

        var current = document.Wires;
        wires = new SpatialWireEntry[current.Count];
        wiresView = Array.AsReadOnly(wires);
        wireGrid.Clear();
        var lastIndex = NoIndex;
        for (var i = 0; i < current.Count; i++)
        {
            var found = previous.Remove(current[i].Id, out var old);
            wires[i] = Entry(current[i], found ? old.Entry : null);
            Insert(i, wires[i]);
            everythingChanged |= found && old.Index < lastIndex;
            lastIndex = found ? old.Index : lastIndex;
            if (!found || !ReferenceEquals(old.Entry, wires[i]))
            {
                changedWires.Add(wires[i]);
            }

            if (found && !ReferenceEquals(old.Entry, wires[i]))
            {
                changedWires.Add(old.Entry);
            }
        }

        foreach (var removed in previous.Values)
        {
            changedWires.Add(removed.Entry);
        }

        RebuildAttachments();
        wireOrderVersion = document.WireOrderVersion;
    }

    private void RebuildAttachments()
    {
        wiresByNode.Clear();
        for (var i = 0; i < wires.Length; i++)
        {
            AddAttachment(wires[i].Wire.From.AttachedNodeId, i);
            AddAttachment(wires[i].Wire.To.AttachedNodeId, i);
        }
    }

    private void AddAttachment(string? nodeId, int wireIndex)
    {
        if (nodeId is null)
        {
            return;
        }

        if (!wiresByNode.TryGetValue(nodeId, out var list))
        {
            list = [];
            wiresByNode.Add(nodeId, list);
        }

        list.Add(wireIndex);
    }

    // Routing is the costly part, so a new label measurer keeps the cached route and only files the chip again.
    private SpatialWireEntry Entry(DiagramWire wire, SpatialWireEntry? cached)
    {
        var from = wire.From.AttachedNodeId is { } fromId ? document.GetNode(fromId) : null;
        var to = wire.To.AttachedNodeId is { } toId ? document.GetNode(toId) : null;
        var routeIsCurrent = cached is not null && cached.IsCurrent(wire, from, to);
        if (routeIsCurrent && (!labelsStale || wire.Label.Length == 0))
        {
            return cached!;
        }

        var geometry = routeIsCurrent ? cached!.Geometry : WireRouter.Build(document, wire);

        // The polyline cuts the corners of curves, so everything filed from it grows by its deviation to cover the drawn stroke.
        var margin = WireArrowHead.Length(wire.Width) + (wire.Width / 2) + WireHaloMargin + geometry.PolylineDeviation;
        var stroke = PointsBounds(geometry.Polyline);
        var route = Union(stroke, PointsBounds([geometry.Terminals.Start, geometry.Terminals.End]));
        var drawn = route.Inflate(margin);
        GeoRect? label = wire.Label.Length == 0 ? null : geometry.LabelBox(MeasureLabel(wire), LabelHeight(wire));
        var bounds = label is { } box ? Union(drawn, box) : drawn;
        return new SpatialWireEntry(wire, from, to, geometry, stroke, route, bounds, Footprint(geometry, margin, label));
    }

    private double MeasureLabel(DiagramWire wire)
    {
        var width = labelMeasurer.WireLabelWidth(wire, textMetrics);
        if (!double.IsFinite(width) || width < 0)
        {
            throw new InvalidOperationException($"The label measurer returned {width} for wire '{wire.Id}'; widths must be finite and not negative.");
        }

        return width;
    }

    // Large fonts make chips taller than the fixed label box, which must still cover them.
    private double LabelHeight(DiagramWire wire) => Math.Max(WireGeometry.LabelHeight, textMetrics.WireChip(wire.TextStyle).Height);

    private void Insert(int index, SpatialWireEntry entry)
    {
        foreach (var piece in entry.FootprintPieces)
        {
            wireGrid.Insert(index, piece);
        }
    }

    private void Remove(int index, SpatialWireEntry entry)
    {
        foreach (var piece in entry.FootprintPieces)
        {
            wireGrid.Remove(index, piece);
        }
    }
}
