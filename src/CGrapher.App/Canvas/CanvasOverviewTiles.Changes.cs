using CGrapher.Core.Geometry;
using CGrapher.Core.Model;
using CGrapher.Core.Routing;
using CGrapher.Core.Spatial;
using Microsoft.Graphics.Canvas;

namespace CGrapher.App.Canvas;

internal sealed partial class CanvasOverviewTiles
{
    private const int NoRevision = -1;

    // Nodes being dragged, and wires attached to them, change every frame, so they are drawn live over the tiles rather than recorded into them.
    private readonly HashSet<string> liveWires = new(StringComparer.Ordinal);
    private IReadOnlySet<string> liveNodes = new HashSet<string>(StringComparer.Ordinal);
    private int selectionRevision = NoRevision;

    // The device, colours and resolution change every tile.
    private void TrackDevice(CanvasDevice sessionDevice, CanvasFrame frame)
    {
        if (sessionDevice != device || frame.Colors != colors || frame.Dpi != dpi)
        {
            Release();
            device = sessionDevice;
            colors = frame.Colors;
            dpi = frame.Dpi;
        }
    }

    // Runs after the content refresh, so the move that started a drag still clears the tiles under the dragged nodes' old place.
    private void TrackLiveItems()
    {
        if (ReferenceEquals(scene.MovingIds, liveNodes))
        {
            return;
        }

        ForgetLiveItems();
        liveNodes = scene.MovingIds;
        liveWires.Clear();
        foreach (var id in liveNodes)
        {
            liveWires.UnionWith(scene.Spatial.WiresAttachedTo(id).Select(entry => entry.Wire.Id));
        }

        ForgetLiveItems();
    }

    private void ForgetLiveItems()
    {
        ForgetNodes(liveNodes);
        foreach (var id in liveWires)
        {
            if (scene.Spatial.FindWire(id) is { } entry)
            {
                ForgetWire(entry);
            }
        }
    }

    // The revision says whether the selection changed at all, so a large unchanged selection costs nothing per frame.
    private void TrackSelection(CanvasFrame frame)
    {
        if (selectionRevision == scene.SelectionRevision)
        {
            return;
        }

        selectionRevision = scene.SelectionRevision;
        if (selected.Count == frame.SelectedIds.Count && selected.SetEquals(frame.SelectedIds))
        {
            return;
        }

        ForgetNodes(selected.Where(id => !frame.SelectedIds.Contains(id)).ToArray());
        ForgetNodes(frame.SelectedIds.Where(id => !selected.Contains(id)).ToArray());
        selected.Clear();
        selected.UnionWith(frame.SelectedIds);
    }

    private void ForgetNodes(IEnumerable<string> ids)
    {
        foreach (var id in ids)
        {
            if (scene.Document.FindNode(id) is { IsSection: false } node)
            {
                ForgetArea(SpatialIndex.NodeBounds(node).Inflate(SelectionMargin));
            }
        }
    }

    private void OnSpatialChanged(object? sender, SpatialChangedEventArgs args)
    {
        everythingChanged |= args.Everything;
        foreach (var change in args.Nodes)
        {
            if (!liveNodes.Contains(change.Id))
            {
                ForgetArea(change.Bounds.Inflate(SelectionMargin));
            }
        }

        foreach (var entry in args.Wires)
        {
            if (!liveWires.Contains(entry.Wire.Id))
            {
                ForgetWire(entry);
            }
        }
    }

    // A long wire's box covers far more tiles than its route crosses, so the route is walked in tile-sized pieces.
    private void ForgetWire(SpatialWireEntry entry)
    {
        var reach = (entry.Wire.Width / 2) + WireRouter.ElbowCornerRadius;
        var points = entry.Geometry.Polyline;
        for (var i = 1; i < points.Count; i++)
        {
            var (start, end) = (points[i - 1], points[i]);
            var pieces = Math.Max(1, (int)Math.Ceiling(start.DistanceTo(end) / TileSize));
            for (var piece = 0; piece < pieces; piece++)
            {
                var from = start.Lerp(end, (double)piece / pieces);
                var to = start.Lerp(end, (double)(piece + 1) / pieces);
                ForgetArea(GeoRect.FromCorners(from, to).Inflate(reach));
            }
        }
    }

    private void ForgetChangedContent()
    {
        if (!everythingChanged)
        {
            return;
        }

        everythingChanged = false;
        foreach (var tile in tiles.Values)
        {
            tile.ForgetContent();
        }
    }

    private void ForgetArea(GeoRect area)
    {
        var (left, top, right, bottom) = (Cell(area.X), Cell(area.Y), Cell(area.Right), Cell(area.Bottom));
        if (((long)right - left + 1) * ((long)bottom - top + 1) > tiles.Count)
        {
            foreach (var (key, tile) in tiles)
            {
                if (TileRect(key).Intersects(area))
                {
                    tile.ForgetContent();
                }
            }

            return;
        }

        for (var row = top; row <= bottom; row++)
        {
            for (var column = left; column <= right; column++)
            {
                if (tiles.TryGetValue(Key(column, row), out var tile))
                {
                    tile.ForgetContent();
                }
            }
        }
    }

    // Live items go over the tiles in z-order: wires, shapes, then selection outlines.
    private void DrawLiveItems(CanvasDrawingSession session, CanvasFrame frame)
    {
        if (liveNodes.Count == 0)
        {
            return;
        }

        scene.WiresIn(frame.Visible, queriedWires);
        foreach (var entry in queriedWires)
        {
            if (!IsRecorded(entry))
            {
                CanvasOverviewPainter.DrawWire(session, entry, frame.Visible, frame.Colors, resources);
            }
        }

        scene.NodesIn(frame.Visible, queriedNodes);
        foreach (var node in queriedNodes)
        {
            if (IsLive(node))
            {
                CanvasOverviewPainter.DrawNode(session, node, scene.ClipOf(node), frame.Colors, resources);
            }
        }

        foreach (var node in queriedNodes)
        {
            if (IsLive(node) && frame.SelectedIds.Contains(node.Id))
            {
                CanvasOverviewPainter.DrawSelection(session, node, frame.Colors, resources.Strokes);
            }
        }
    }

    private bool IsLive(DiagramNode node) => !node.IsSection && liveNodes.Contains(node.Id);
}
