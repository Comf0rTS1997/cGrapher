using System.Numerics;
using CGrapher.Core.Geometry;
using CGrapher.Core.Model;
using CGrapher.Core.Routing;
using CGrapher.Core.Spatial;
using Microsoft.Graphics.Canvas;

namespace CGrapher.App.Canvas;

internal sealed partial class CanvasRenderer
{
    private const float GhostOpacity = .25f;
    private const int NoSelectionRevision = -1;
    private const double SelectedHaloOpacity = .3;
    private const double HoverHaloOpacity = .16;

    // Text between geometry makes Direct2D flush its batch, so uncovered labels are drawn together after the strokes.
    private readonly List<(DiagramWire Wire, CanvasWireVisual Visual)> deferredWireLabels = [];

    // Reused every frame so queries allocate nothing; the chip query runs inside the visible-wire loop, so it has a list of its own.
    private readonly List<SpatialWireEntry> visibleWires = [];
    private readonly List<SpatialWireEntry> wiresUnderChip = [];

    // Selected wires are looked up once per selection change rather than among a possibly huge selection every frame.
    private string[] selectedWireIds = [];
    private int haloSelectionRevision = NoSelectionRevision;

    private void DrawWires(CanvasDrawingSession session, CanvasFrame frame)
    {
        deferredWireLabels.Clear();
        scene.WiresIn(frame.Visible, visibleWires);
        foreach (var entry in visibleWires)
        {
            var wire = entry.Wire;
            var visual = resources.Geometry.Wire(entry, frame.TextMetrics);
            if (!visual.Bounds.Intersects(frame.Visible) || !IsInView(entry, frame))
            {
                continue;
            }

            if (wire.Id != frame.GhostWireId)
            {
                DrawWire(session, frame, entry, visual, true);
                continue;
            }

            using (session.CreateLayer(GhostOpacity))
            {
                DrawWire(session, frame, entry, visual, false);
            }
        }

        foreach (var (wire, visual) in deferredWireLabels)
        {
            DrawWireLabel(session, frame, wire, visual);
        }
    }

    // The overview draws no single wire, so selected and hovered wires get their halo over it.
    private void DrawOverviewWireHalos(CanvasDrawingSession session, CanvasFrame frame)
    {
        if (haloSelectionRevision != scene.SelectionRevision)
        {
            haloSelectionRevision = scene.SelectionRevision;
            selectedWireIds = frame.SelectedIds.Where(id => scene.Document.FindWire(id) is not null).ToArray();
        }

        string[] ids = frame.HoverWireId is { } hoverId ? [.. selectedWireIds, hoverId] : selectedWireIds;
        foreach (var id in ids)
        {
            if (scene.Spatial.FindWire(id) is not { } entry)
            {
                continue;
            }

            var visual = resources.Geometry.Wire(entry, frame.TextMetrics);
            if (visual.Bounds.Intersects(frame.Visible))
            {
                DrawHalo(session, frame, entry.Wire, visual);
            }
        }
    }

    private void DrawHalo(CanvasDrawingSession session, CanvasFrame frame, DiagramWire wire, CanvasWireVisual visual)
    {
        if (HaloOpacity(frame, wire) is { } haloOpacity)
        {
            var halo = CanvasColors.WithOpacity(frame.Colors.Accent, haloOpacity);
            session.DrawGeometry(visual.Path, halo, (float)wire.Width + (float)CanvasGeometryCache.HaloExtraWidth, resources.Strokes.Round);
        }
    }

    private void DrawWire(CanvasDrawingSession session, CanvasFrame frame, SpatialWireEntry entry, CanvasWireVisual visual, bool mayDeferLabel)
    {
        var wire = entry.Wire;
        var color = CanvasColors.FromRgb(frame.Colors.Swatch(wire.Color).Stroke);
        DrawHalo(session, frame, wire, visual);

        // Pieces of a long dashed route continue its dash pattern, so dashing only those in view draws the same as dashing it all.
        visual.Stroke(session, color, (float)wire.Width, wire.Dashed ? resources.Strokes.RoundDashed : resources.Strokes.Round, frame.Visible);
        foreach (var arrow in visual.Arrows)
        {
            session.FillGeometry(arrow, color);
        }

        if (wire.Label.Length == 0 || wire.Id == frame.EditingId)
        {
            return;
        }

        if (mayDeferLabel && IsTopmostWireUnder(entry, WireChipRect(wire, visual, frame.TextMetrics), frame.TextMetrics))
        {
            deferredWireLabels.Add((wire, visual));
            return;
        }

        DrawWireLabel(session, frame, wire, visual);
    }

    // Drawing the chip later changes nothing when no wire above this one reaches into it with its stroke, arrowheads, halo or chip.
    private bool IsTopmostWireUnder(SpatialWireEntry entry, GeoRect chip, DiagramTextMetrics metrics)
    {
        scene.WiresIn(chip, wiresUnderChip);
        var index = wiresUnderChip.Count - 1;
        for (; index >= 0 && !ReferenceEquals(wiresUnderChip[index], entry); index--)
        {
            if (Reaches(wiresUnderChip[index], chip, metrics))
            {
                return false;
            }
        }

        return index >= 0;
    }

    // A long wire's box crosses most views while its route crosses few, and Direct2D tessellates the whole route of every wire it is given.
    private bool IsInView(SpatialWireEntry entry, CanvasFrame frame) => Reaches(entry, frame.Visible, frame.TextMetrics);

    // The route is checked first, so the labels of wires far away are not laid out just to be measured.
    private bool Reaches(SpatialWireEntry entry, GeoRect chip, DiagramTextMetrics metrics)
    {
        var wire = entry.Wire;
        var reach = (wire.Width / 2) + (CanvasGeometryCache.HaloExtraWidth / 2) + WireArrowHead.Length(wire.Width) + entry.Geometry.PolylineDeviation;
        var area = chip.Inflate(reach);
        var points = entry.Geometry.Polyline;
        for (var i = 1; i < points.Count; i++)
        {
            if (CanvasPathGeometry.SegmentIntersects(points[i - 1], points[i], area))
            {
                return true;
            }
        }

        if (points.Count == 1 && area.Contains(points[0]))
        {
            return true;
        }

        return wire.Label.Length > 0 && WireChipRect(wire, resources.Geometry.Wire(entry, metrics), metrics).Intersects(chip);
    }

    private static double? HaloOpacity(CanvasFrame frame, DiagramWire wire)
    {
        if (frame.SelectedIds.Contains(wire.Id))
        {
            return SelectedHaloOpacity;
        }

        return wire.Id == frame.HoverWireId ? HoverHaloOpacity : null;
    }

    // The chip is centred on the route midpoint; its measured width needs no text layout, so wires only tested here lay none out.
    private GeoRect WireChipRect(DiagramWire wire, CanvasWireVisual visual, DiagramTextMetrics metrics)
    {
        var anchor = visual.Geometry.LabelAnchor;
        var width = resources.Text.WireLabelWidth(wire, metrics);
        var height = metrics.WireChip(wire.TextStyle).Height;
        return new GeoRect(anchor.X - (width * CanvasRatios.Half), anchor.Y - (height * CanvasRatios.Half), width, height);
    }

    // The chip masks the wire with the canvas background.
    private void DrawWireLabel(CanvasDrawingSession session, CanvasFrame frame, DiagramWire wire, CanvasWireVisual visual)
    {
        var chip = resources.Text.WireLabel(wire, frame.TextMetrics);
        var anchor = visual.Geometry.LabelAnchor;
        var radius = CanvasTextStyles.ChipCornerRadius;
        session.FillRoundedRectangle(CanvasPathGeometry.ToRect(WireChipRect(wire, visual, frame.TextMetrics)), radius, radius, frame.Colors.Background);
        var origin = new Vector2((float)(anchor.X - (chip.TextWidth * CanvasRatios.Half)), (float)(anchor.Y - (chip.TextHeight * CanvasRatios.Half)));
        session.DrawTextLayout(chip.Layout, origin, frame.Colors.TextColor(wire.TextStyle.TextColor, frame.Colors.TextSecondary));
    }
}
